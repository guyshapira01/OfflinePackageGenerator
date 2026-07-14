using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace OfflinePackageGenerator
{
    /// <summary>
    /// Aggregates structured error / warning information across a publish run
    /// and produces a CSV of row-level errors plus a JSON summary.
    /// Thread-safe.
    /// </summary>
    internal sealed class ErrorReport
    {
        private readonly ConcurrentQueue<RowError> _rowErrors = new ConcurrentQueue<RowError>();
        private readonly ConcurrentQueue<ImageFailure> _imageFailures = new ConcurrentQueue<ImageFailure>();
        private readonly ConcurrentDictionary<string, TableStats> _tableStats = new ConcurrentDictionary<string, TableStats>();
        private readonly ConcurrentDictionary<string, CatalogStats> _catalogStats = new ConcurrentDictionary<string, CatalogStats>();
        private readonly List<string> _fatalMessages = new List<string>();
        private readonly object _fatalLock = new object();

        public string AddKey { get; }
        public string CdName { get; set; }
        public DateTime StartedAt { get; } = DateTime.Now;
        public DateTime? FinishedAt { get; private set; }

        public int ImagesRequested;
        public int ImagesCopied;
        public int ImagesMissing;
        public int ImagesResized;
        public int ImagesResizeFailed;

        public string CsvPath { get; }
        public string JsonPath { get; }

        public ErrorReport(string addKey, string logPath)
        {
            AddKey = addKey;
            string dir = Path.GetDirectoryName(logPath) ?? AppDomain.CurrentDomain.BaseDirectory;
            string baseName = Path.GetFileNameWithoutExtension(logPath);
            CsvPath = Path.Combine(dir, baseName + "_errors.csv");
            JsonPath = Path.Combine(dir, baseName + "_summary.json");
        }

        public int RowErrorCount => _rowErrors.Count;
        public int ImageFailureCount => _imageFailures.Count;
        public bool HasFatal { get { lock (_fatalLock) return _fatalMessages.Count > 0; } }

        // Snapshot accessors used by the HTML report renderer.
        public IEnumerable<CatalogStats> GetCatalogStatsSnapshot()
        {
            return _catalogStats.Values.OrderBy(v => v.CatalogKey).ToList();
        }
        public IEnumerable<TableStats> GetTableStatsSnapshot()
        {
            return _tableStats.Values.OrderBy(v => v.CatalogKey).ThenBy(v => v.Table).ToList();
        }
        public IReadOnlyList<string> GetFatalsSnapshot()
        {
            lock (_fatalLock) return _fatalMessages.ToArray();
        }

        public void AddRowError(string catalogKey, string table, long rowIndex, string primaryKey,
                                string column, string sourceType, string targetType, string value, string message)
        {
            _rowErrors.Enqueue(new RowError
            {
                Timestamp = DateTime.Now,
                CatalogKey = catalogKey,
                Table = table,
                RowIndex = rowIndex,
                PrimaryKey = primaryKey,
                Column = column,
                SourceType = sourceType,
                TargetType = targetType,
                Value = value,
                Message = message
            });
        }

        public void AddImageFailure(string fileName, string phase, string message)
        {
            _imageFailures.Enqueue(new ImageFailure
            {
                Timestamp = DateTime.Now,
                FileName = fileName,
                Phase = phase,
                Message = message
            });
        }

        public void AddFatal(string message)
        {
            lock (_fatalLock) _fatalMessages.Add(DateTime.Now.ToString("s") + " " + message);
        }

        public TableStats GetTableStats(string catalogKey, string table)
        {
            return _tableStats.GetOrAdd(catalogKey + "|" + table,
                _ => new TableStats { CatalogKey = catalogKey, Table = table });
        }

        public CatalogStats GetCatalogStats(string catalogKey)
        {
            return _catalogStats.GetOrAdd(catalogKey, k => new CatalogStats { CatalogKey = k });
        }

        public void Complete()
        {
            FinishedAt = DateTime.Now;
            try { WriteCsv(); } catch { /* never let reporting break the run */ }
            try { WriteJson(); } catch { }
        }

        private void WriteCsv()
        {
            if (_rowErrors.IsEmpty && _imageFailures.IsEmpty) return;
            using (var sw = new StreamWriter(CsvPath, false, new UTF8Encoding(true)))
            {
                sw.WriteLine("Timestamp,Kind,CatalogKey,Table,RowIndex,PrimaryKey,Column,SourceType,TargetType,Value,Message");
                foreach (var e in _rowErrors)
                {
                    sw.WriteLine(string.Join(",",
                        Csv(e.Timestamp.ToString("s")), "Row", Csv(e.CatalogKey), Csv(e.Table),
                        e.RowIndex.ToString(CultureInfo.InvariantCulture), Csv(e.PrimaryKey), Csv(e.Column),
                        Csv(e.SourceType), Csv(e.TargetType), Csv(e.Value), Csv(e.Message)));
                }
                foreach (var f in _imageFailures)
                {
                    sw.WriteLine(string.Join(",",
                        Csv(f.Timestamp.ToString("s")), "Image", "", Csv(f.Phase), "0", Csv(f.FileName),
                        "", "", "", "", Csv(f.Message)));
                }
            }
        }

        private void WriteJson()
        {
            var sb = new StringBuilder();
            sb.Append('{');
            sb.Append("\"addKey\":").Append(Json(AddKey)).Append(',');
            sb.Append("\"cdName\":").Append(Json(CdName)).Append(',');
            sb.Append("\"startedAt\":\"").Append(StartedAt.ToString("s")).Append("\",");
            sb.Append("\"finishedAt\":\"").Append((FinishedAt ?? DateTime.Now).ToString("s")).Append("\",");
            sb.Append("\"durationSeconds\":").Append(((FinishedAt ?? DateTime.Now) - StartedAt).TotalSeconds.ToString("F1", CultureInfo.InvariantCulture)).Append(',');
            sb.Append("\"rowErrorCount\":").Append(_rowErrors.Count).Append(',');
            sb.Append("\"imageFailureCount\":").Append(_imageFailures.Count).Append(',');

            sb.Append("\"images\":{");
            sb.Append("\"requested\":").Append(ImagesRequested).Append(',');
            sb.Append("\"copied\":").Append(ImagesCopied).Append(',');
            sb.Append("\"missing\":").Append(ImagesMissing).Append(',');
            sb.Append("\"resized\":").Append(ImagesResized).Append(',');
            sb.Append("\"resizeFailed\":").Append(ImagesResizeFailed);
            sb.Append("},");

            sb.Append("\"catalogs\":[");
            bool first = true;
            foreach (var c in _catalogStats.Values.OrderBy(v => v.CatalogKey))
            {
                if (!first) sb.Append(','); first = false;
                sb.Append('{');
                sb.Append("\"key\":").Append(Json(c.CatalogKey)).Append(',');
                sb.Append("\"status\":").Append(Json(c.Status)).Append(',');
                sb.Append("\"durationSeconds\":").Append(c.DurationSeconds.ToString("F1", CultureInfo.InvariantCulture)).Append(',');
                sb.Append("\"sqlMs\":").Append(c.SqlMs).Append(',');
                sb.Append("\"accessMs\":").Append(c.AccessMs).Append(',');
                sb.Append("\"error\":").Append(Json(c.Error));
                sb.Append('}');
            }
            sb.Append("],");

            sb.Append("\"tables\":[");
            first = true;
            foreach (var t in _tableStats.Values.OrderBy(v => v.CatalogKey).ThenBy(v => v.Table))
            {
                if (!first) sb.Append(','); first = false;
                sb.Append('{');
                sb.Append("\"catalogKey\":").Append(Json(t.CatalogKey)).Append(',');
                sb.Append("\"table\":").Append(Json(t.Table)).Append(',');
                sb.Append("\"loaded\":").Append(t.Loaded).Append(',');
                sb.Append("\"inserted\":").Append(t.Inserted).Append(',');
                sb.Append("\"skipped\":").Append(t.Skipped).Append(',');
                sb.Append("\"sqlMs\":").Append(t.SqlMs).Append(',');
                sb.Append("\"accessMs\":").Append(t.AccessMs);
                sb.Append('}');
            }
            sb.Append("],");

            lock (_fatalLock)
            {
                sb.Append("\"fatal\":[");
                for (int i = 0; i < _fatalMessages.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(Json(_fatalMessages[i]));
                }
                sb.Append(']');
            }
            sb.Append('}');
            File.WriteAllText(JsonPath, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Csv(string v)
        {
            if (v == null) return "";
            bool needsQuotes = v.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            v = v.Replace("\"", "\"\"");
            return needsQuotes ? "\"" + v + "\"" : v;
        }

        private static string Json(string v)
        {
            if (v == null) return "null";
            var sb = new StringBuilder(v.Length + 2);
            sb.Append('"');
            foreach (var ch in v)
            {
                switch (ch)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20) sb.AppendFormat("\\u{0:x4}", (int)ch);
                        else sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        internal sealed class RowError
        {
            public DateTime Timestamp;
            public string CatalogKey;
            public string Table;
            public long RowIndex;
            public string PrimaryKey;
            public string Column;
            public string SourceType;
            public string TargetType;
            public string Value;
            public string Message;
        }

        internal sealed class ImageFailure
        {
            public DateTime Timestamp;
            public string FileName;
            public string Phase;
            public string Message;
        }

        internal sealed class TableStats
        {
            public string CatalogKey;
            public string Table;
            public long Loaded;
            public long Inserted;
            public long Skipped;
            /// <summary>Total time spent querying SQL Server for this table (ms).</summary>
            public long SqlMs;
            /// <summary>Total time spent inserting into Access for this table (ms).</summary>
            public long AccessMs;
        }

        internal sealed class CatalogStats
        {
            public string CatalogKey;
            public string Status = "Pending";
            public double DurationSeconds;
            /// <summary>Aggregated SQL time for this catalog (ms).</summary>
            public long SqlMs;
            /// <summary>Aggregated Access write time for this catalog (ms).</summary>
            public long AccessMs;
            public string Error;
        }
    }
}
