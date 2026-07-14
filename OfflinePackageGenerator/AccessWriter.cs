using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Threading.Tasks;

namespace OfflinePackageGenerator
{
    /// <summary>
    /// Writes DataTables into an Access MDB file.
    /// - Batches inserts inside transactions (BatchSize rows per transaction).
    /// - If a batch fails, replays it row-by-row so a single bad row skips itself
    ///   instead of dropping the whole batch.
    /// - Row-level errors are logged and reported via ErrorReport; batch/connection
    ///   level errors bubble up so the caller can decide whether to abort the catalog.
    /// </summary>
    internal sealed class AccessWriter : IDisposable
    {
        private readonly OleDbConnection _con;
        private readonly FileLogger _log;
        private readonly ErrorReport _report;
        private readonly Dictionary<string, Dictionary<string, OleDbType>> _schemaCache =
            new Dictionary<string, Dictionary<string, OleDbType>>(StringComparer.OrdinalIgnoreCase);

        public int BatchSize { get; set; } = 500;
        /// <summary>Current catalog key, used only for error reporting context.</summary>
        public string CurrentCatalogKey { get; set; }

        public AccessWriter(string mdbPath, string provider, FileLogger log = null, ErrorReport report = null)
        {
            _con = new OleDbConnection($"Provider={provider};Data Source={mdbPath};Persist Security Info=False;");
            _log = log;
            _report = report;
        }

        public async Task OpenAsync() { await _con.OpenAsync(); }

        public async Task ExecuteAsync(string sql)
        {
            using (var c = new OleDbCommand(sql, _con)) { c.CommandTimeout = 0; await c.ExecuteNonQueryAsync(); }
        }

        /// <summary>
        /// Inserts every row of <paramref name="data"/> into <paramref name="tableName"/>.
        /// Returns (inserted, skipped). Never throws on a single bad row; only on infrastructure failures.
        /// </summary>
        public async Task<InsertResult> InsertRowsAsync(string tableName, DataTable data)
        {
            var result = new InsertResult();
            if (data == null || data.Rows.Count == 0) return result;
            var sw = System.Diagnostics.Stopwatch.StartNew();

            var targetSchema = GetTargetColumnsWithTypes(tableName);
            var cols = data.Columns.Cast<DataColumn>()
                .Where(c => targetSchema.ContainsKey(c.ColumnName))
                .ToList();
            if (cols.Count == 0) return result;

            string sql = $"INSERT INTO [{tableName}] ({string.Join(",", cols.Select(c => "[" + c.ColumnName + "]"))}) VALUES ({string.Join(",", cols.Select(c => "?"))})";
            string pkColumn = data.Columns.Contains("PKEY") ? "PKEY" : null;

            int total = data.Rows.Count;
            int offset = 0;
            while (offset < total)
            {
                int take = Math.Min(BatchSize, total - offset);
                var batchRows = new List<DataRow>(take);
                for (int i = 0; i < take; i++) batchRows.Add(data.Rows[offset + i]);

                var batchRes = await TryInsertBatchAsync(tableName, sql, cols, targetSchema, batchRows, offset, pkColumn, transactional: true).ConfigureAwait(false);
                if (batchRes.Ok)
                {
                    result.Inserted += batchRes.Inserted;
                }
                else
                {
                    _log?.Warn($"Batch failed for [{tableName}] rows {offset}..{offset + take - 1}. Retrying row-by-row.");
                    var perRow = await TryInsertBatchAsync(tableName, sql, cols, targetSchema, batchRows, offset, pkColumn, transactional: false).ConfigureAwait(false);
                    result.Inserted += perRow.Inserted;
                    result.Skipped += (take - perRow.Inserted);
                }
                offset += take;
            }
            sw.Stop();
            result.ElapsedMs = sw.ElapsedMilliseconds;
            return result;
        }

        private async Task<BatchOutcome> TryInsertBatchAsync(
            string tableName, string sql, List<DataColumn> cols,
            Dictionary<string, OleDbType> targetSchema, List<DataRow> rows,
            int baseIndex, string pkColumn, bool transactional)
        {
            int inserted = 0;
            OleDbTransaction tx = null;
            try
            {
                if (transactional) tx = _con.BeginTransaction();
                using (var cmd = new OleDbCommand(sql, _con, tx))
                {
                    cmd.CommandTimeout = 0;
                    foreach (var col in cols)
                        cmd.Parameters.Add(new OleDbParameter { OleDbType = targetSchema[col.ColumnName] });

                    for (int r = 0; r < rows.Count; r++)
                    {
                        var row = rows[r];
                        try
                        {
                            BindParameters(cmd, cols, row);
                            await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
                            inserted++;
                        }
                        catch (Exception exRow)
                        {
                            if (transactional)
                            {
                                try { tx?.Rollback(); } catch { }
                                return new BatchOutcome { Ok = false, Inserted = 0 };
                            }

                            long absoluteIndex = baseIndex + r;
                            string pk = pkColumn != null ? SafeToString(row[pkColumn]) : "";
                            string paramSummary = BuildParamSummary(cmd, cols, row);
                            _log?.Error($"Row insert failed [{tableName}] row #{absoluteIndex} PKEY={pk}: {exRow.Message} | {paramSummary}");
                            _report?.AddRowError(CurrentCatalogKey, tableName, absoluteIndex, pk, "", "", "", "", exRow.Message);
                        }
                    }

                    if (transactional) tx.Commit();
                    return new BatchOutcome { Ok = true, Inserted = inserted };
                }
            }
            catch (Exception exBatch)
            {
                if (transactional)
                {
                    try { tx?.Rollback(); } catch { }
                    _log?.Warn($"Batch commit failed for [{tableName}]: {exBatch.Message}");
                    return new BatchOutcome { Ok = false, Inserted = 0 };
                }
                _log?.Error($"Fatal per-row failure for [{tableName}]: {exBatch.Message}");
                throw;
            }
            finally
            {
                if (transactional) { try { tx?.Dispose(); } catch { } }
            }
        }

        private static void BindParameters(OleDbCommand cmd, List<DataColumn> cols, DataRow row)
        {
            for (int i = 0; i < cols.Count; i++)
            {
                var value = row[cols[i]];
                var accessType = cmd.Parameters[i].OleDbType;

                if (value == DBNull.Value)
                {
                    cmd.Parameters[i].Value = DBNull.Value;
                }
                else if (value is decimal dec)
                {
                    if (accessType == OleDbType.Integer || accessType == OleDbType.SmallInt || accessType == OleDbType.TinyInt)
                        cmd.Parameters[i].Value = decimal.ToInt32(dec);
                    else if (accessType == OleDbType.BigInt)
                        cmd.Parameters[i].Value = decimal.ToInt64(dec);
                    else
                        cmd.Parameters[i].Value = decimal.ToDouble(dec);
                }
                else if (value is DateTime dt)
                {
                    if (dt.Year < 1900) cmd.Parameters[i].Value = DBNull.Value;
                    else cmd.Parameters[i].Value = dt;
                }
                else if (value is string str && IsNumericType(accessType))
                {
                    if (string.IsNullOrWhiteSpace(str) || !TryConvertToNumeric(str, accessType, out var numericValue))
                        cmd.Parameters[i].Value = DBNull.Value;
                    else
                        cmd.Parameters[i].Value = numericValue;
                }
                else
                {
                    cmd.Parameters[i].Value = value;
                }
            }
        }

        private static string BuildParamSummary(OleDbCommand cmd, List<DataColumn> cols, DataRow row)
        {
            return string.Join(", ", cols.Select((c, i) =>
                $"{c.ColumnName}={GetSafeValue(row[cols[i]])}(SrcType:{row[cols[i]]?.GetType().Name ?? "null"},TgtType:{cmd.Parameters[i].OleDbType})"));
        }

        private static string SafeToString(object v)
        {
            if (v == null || v == DBNull.Value) return "";
            return Convert.ToString(v);
        }

        private static string GetSafeValue(object value)
        {
            if (value == null || value == DBNull.Value) return "NULL";
            if (value is string s) return s.Length > 50 ? $"'{s.Substring(0, 47)}...'" : $"'{s}'";
            if (value is byte[] bytes) return $"byte[{bytes.Length}]";
            return value.ToString();
        }

        private static bool IsNumericType(OleDbType type)
        {
            return type == OleDbType.Integer || type == OleDbType.SmallInt || type == OleDbType.TinyInt ||
                   type == OleDbType.BigInt || type == OleDbType.Single || type == OleDbType.Double ||
                   type == OleDbType.Decimal || type == OleDbType.Numeric || type == OleDbType.Currency ||
                   type == OleDbType.UnsignedTinyInt || type == OleDbType.UnsignedSmallInt ||
                   type == OleDbType.UnsignedInt || type == OleDbType.UnsignedBigInt;
        }

        private static bool TryConvertToNumeric(string str, OleDbType targetType, out object result)
        {
            result = null;
            str = str.Trim();
            try
            {
                if (targetType == OleDbType.Integer || targetType == OleDbType.SmallInt || targetType == OleDbType.TinyInt)
                {
                    if (int.TryParse(str, out int intValue)) { result = intValue; return true; }
                }
                else if (targetType == OleDbType.BigInt)
                {
                    if (long.TryParse(str, out long longValue)) { result = longValue; return true; }
                }
                else if (targetType == OleDbType.Single)
                {
                    if (float.TryParse(str, out float floatValue)) { result = floatValue; return true; }
                }
                else if (targetType == OleDbType.Double || targetType == OleDbType.Currency)
                {
                    if (double.TryParse(str, out double doubleValue)) { result = doubleValue; return true; }
                }
                else if (targetType == OleDbType.Decimal || targetType == OleDbType.Numeric)
                {
                    if (decimal.TryParse(str, out decimal decValue)) { result = decValue; return true; }
                }
            }
            catch { return false; }
            return false;
        }

        private Dictionary<string, OleDbType> GetTargetColumnsWithTypes(string table)
        {
            if (_schemaCache.TryGetValue(table, out var cached)) return cached;
            var result = new Dictionary<string, OleDbType>(StringComparer.OrdinalIgnoreCase);
            var schema = _con.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, table, null });
            foreach (DataRow row in schema.Rows)
            {
                string columnName = Convert.ToString(row["COLUMN_NAME"]);
                int dataType = Convert.ToInt32(row["DATA_TYPE"]);
                result[columnName] = MapAccessTypeToOleDbType(dataType);
            }
            _schemaCache[table] = result;
            return result;
        }

        private static OleDbType MapAccessTypeToOleDbType(int accessDataType)
        {
            switch (accessDataType)
            {
                case 2: return OleDbType.SmallInt;
                case 3: return OleDbType.Integer;
                case 4: return OleDbType.Single;
                case 5: return OleDbType.Double;
                case 6: return OleDbType.Currency;
                case 7: return OleDbType.Date;
                case 11: return OleDbType.Boolean;
                case 17: return OleDbType.UnsignedTinyInt;
                case 20: return OleDbType.BigInt;
                case 72: return OleDbType.Guid;
                case 128: return OleDbType.Binary;
                case 129: return OleDbType.VarChar;
                case 130: return OleDbType.VarWChar;
                case 131: return OleDbType.Numeric;
                case 135: return OleDbType.DBDate;
                case 200: return OleDbType.Variant;
                case 201: return OleDbType.LongVarChar;
                case 202: return OleDbType.LongVarWChar;
                case 203: return OleDbType.LongVarBinary;
                default: return OleDbType.Variant;
            }
        }

        public void Dispose() => _con.Dispose();

        internal struct InsertResult
        {
            public long Inserted;
            public long Skipped;
            public long ElapsedMs;
        }

        private struct BatchOutcome
        {
            public bool Ok;
            public int Inserted;
        }
    }
}
