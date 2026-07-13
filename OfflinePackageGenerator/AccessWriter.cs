using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Linq;
using System.Threading.Tasks;

namespace OfflinePackageGenerator
{
    internal sealed class AccessWriter : IDisposable
    {
        private readonly OleDbConnection _con;
        private readonly FileLogger _log;
        public AccessWriter(string mdbPath, string provider, FileLogger log = null) 
        { 
            _con = new OleDbConnection($"Provider={provider};Data Source={mdbPath};Persist Security Info=False;"); 
            _log = log;
        }
        public async Task OpenAsync() { await _con.OpenAsync(); }
        public async Task ExecuteAsync(string sql) { using (var c = new OleDbCommand(sql, _con)) { c.CommandTimeout = 0; await c.ExecuteNonQueryAsync(); } }
        public async Task InsertRowsAsync(string tableName, DataTable data)
        {
            if (data.Rows.Count == 0) return;
            var targetSchema = GetTargetColumnsWithTypes(tableName);
            var cols = data.Columns.Cast<DataColumn>()
                .Where(c => targetSchema.ContainsKey(c.ColumnName))
                .ToList();
            if (cols.Count == 0) return;
            
            string sql = $"INSERT INTO [{tableName}] ({string.Join(",", cols.Select(c => "[" + c.ColumnName + "]"))}) VALUES ({string.Join(",", cols.Select(c => "?"))})";
            
            using (var tx = _con.BeginTransaction()) 
            {
                try
                {
                    using (var cmd = new OleDbCommand(sql, _con, tx))
                    {
                        // Create parameters with appropriate OleDbType based on Access schema
                        foreach (var col in cols)
                        {
                            var accessType = targetSchema[col.ColumnName];
                            cmd.Parameters.Add(new OleDbParameter { OleDbType = accessType });
                        }
                        
                        int rowIndex = 0;
                        foreach (DataRow row in data.Rows)
                        {
                            try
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
                                        // Convert decimal based on target Access type
                                        if (accessType == OleDbType.Integer || accessType == OleDbType.SmallInt || accessType == OleDbType.TinyInt)
                                            cmd.Parameters[i].Value = decimal.ToInt32(dec);
                                        else if (accessType == OleDbType.BigInt)
                                            cmd.Parameters[i].Value = decimal.ToInt64(dec);
                                        else
                                            cmd.Parameters[i].Value = decimal.ToDouble(dec);
                                    }
                                    else if (value is DateTime dt)
                                    {
                                        // Access has issues with dates before 1900-01-01
                                        if (dt.Year < 1900)
                                            cmd.Parameters[i].Value = DBNull.Value;
                                        else
                                            cmd.Parameters[i].Value = dt;
                                    }
                                    else if (value is string str && IsNumericType(accessType))
                                    {
                                        // Target is numeric but source is string - try to convert or set to NULL
                                        if (string.IsNullOrWhiteSpace(str) || !TryConvertToNumeric(str, accessType, out var numericValue))
                                        {
                                            cmd.Parameters[i].Value = DBNull.Value;
                                        }
                                        else
                                        {
                                            cmd.Parameters[i].Value = numericValue;
                                        }
                                    }
                                    else
                                    {
                                        cmd.Parameters[i].Value = value;
                                    }
                                }
                                
                                await cmd.ExecuteNonQueryAsync();
                                rowIndex++;
                            }
                            catch (Exception ex)
                            {
                                string errorMsg = $"Error inserting row {rowIndex} into table [{tableName}]";
                                string paramInfo = string.Join(", ", cols.Select((c, i) => 
                                    $"{c.ColumnName}={GetSafeValue(row[cols[i]])} (SourceType:{row[cols[i]]?.GetType().Name ?? "null"}, TargetType:{cmd.Parameters[i].OleDbType}, FinalValue:{cmd.Parameters[i].Value?.GetType().Name ?? "null"})"));
                                
                                _log?.Error($"{errorMsg}\nSQL: {sql}\nParameters: {paramInfo}\nException: {ex.Message}");
                                
                                throw new InvalidOperationException(
                                    $"{errorMsg}\nRow {rowIndex}/{data.Rows.Count}\nTable: {tableName}\nInner: {ex.Message}", ex);
                            }
                        }
                        tx.Commit();
                    }
                }
                catch (Exception ex)
                {
                    try { tx.Rollback(); } catch { }
                    _log?.Error($"Transaction failed for table [{tableName}]: {ex.Message}");
                    throw;
                }
            }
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
            
            // Try to parse as different numeric types based on target
            try
            {
                if (targetType == OleDbType.Integer || targetType == OleDbType.SmallInt || targetType == OleDbType.TinyInt)
                {
                    if (int.TryParse(str, out int intValue))
                    {
                        result = intValue;
                        return true;
                    }
                }
                else if (targetType == OleDbType.BigInt)
                {
                    if (long.TryParse(str, out long longValue))
                    {
                        result = longValue;
                        return true;
                    }
                }
                else if (targetType == OleDbType.Single)
                {
                    if (float.TryParse(str, out float floatValue))
                    {
                        result = floatValue;
                        return true;
                    }
                }
                else if (targetType == OleDbType.Double || targetType == OleDbType.Currency)
                {
                    if (double.TryParse(str, out double doubleValue))
                    {
                        result = doubleValue;
                        return true;
                    }
                }
                else if (targetType == OleDbType.Decimal || targetType == OleDbType.Numeric)
                {
                    if (decimal.TryParse(str, out decimal decValue))
                    {
                        result = decValue;
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
            
            return false;
        }
        
        private HashSet<string> GetTargetColumns(string table)
        {
            var schema = _con.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, table, null });
            return new HashSet<string>(schema.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["COLUMN_NAME"])), StringComparer.OrdinalIgnoreCase);
        }
        
        private Dictionary<string, OleDbType> GetTargetColumnsWithTypes(string table)
        {
            var result = new Dictionary<string, OleDbType>(StringComparer.OrdinalIgnoreCase);
            var schema = _con.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, new object[] { null, null, table, null });
            
            foreach (DataRow row in schema.Rows)
            {
                string columnName = Convert.ToString(row["COLUMN_NAME"]);
                int dataType = Convert.ToInt32(row["DATA_TYPE"]);
                result[columnName] = MapAccessTypeToOleDbType(dataType);
            }
            
            return result;
        }
        
        private static OleDbType MapAccessTypeToOleDbType(int accessDataType)
        {
            // Access/OleDb data type constants
            switch (accessDataType)
            {
                case 2:   // DBTYPE_I2 (SmallInt)
                    return OleDbType.SmallInt;
                case 3:   // DBTYPE_I4 (Integer)
                    return OleDbType.Integer;
                case 4:   // DBTYPE_R4 (Single)
                    return OleDbType.Single;
                case 5:   // DBTYPE_R8 (Double)
                    return OleDbType.Double;
                case 6:   // DBTYPE_CY (Currency)
                    return OleDbType.Currency;
                case 7:   // DBTYPE_DATE (Date)
                    return OleDbType.Date;
                case 11:  // DBTYPE_BOOL (Boolean)
                    return OleDbType.Boolean;
                case 17:  // DBTYPE_UI1 (Byte)
                    return OleDbType.UnsignedTinyInt;
                case 20:  // DBTYPE_I8 (BigInt)
                    return OleDbType.BigInt;
                case 72:  // DBTYPE_GUID
                    return OleDbType.Guid;
                case 128: // DBTYPE_BYTES (Binary)
                    return OleDbType.Binary;
                case 129: // DBTYPE_STR (Text)
                    return OleDbType.VarChar;
                case 130: // DBTYPE_WSTR (Text Unicode)
                    return OleDbType.VarWChar;
                case 131: // DBTYPE_NUMERIC (Decimal)
                    return OleDbType.Numeric;
                case 135: // DBTYPE_DBDATE
                    return OleDbType.DBDate;
                case 200: // DBTYPE_VARIANT
                    return OleDbType.Variant;
                case 201: // DBTYPE_LONGVARCHAR (Memo)
                    return OleDbType.LongVarChar;
                case 202: // DBTYPE_LONGVARWCHAR (Memo Unicode)
                    return OleDbType.LongVarWChar;
                case 203: // DBTYPE_LONGVARBINARY (OLE Object)
                    return OleDbType.LongVarBinary;
                default:
                    return OleDbType.Variant;
            }
        }
        
        public void Dispose() => _con.Dispose();
    }
}
