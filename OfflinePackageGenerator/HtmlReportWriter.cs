using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace OfflinePackageGenerator
{
    /// <summary>
    /// Renders an <see cref="ErrorReport"/> into a self-contained, human-friendly
    /// HTML file placed next to the JSON summary. No external CSS/JS.
    /// </summary>
    internal static class HtmlReportWriter
    {
        public static string Write(ErrorReport report)
        {
            string path = Path.ChangeExtension(report.JsonPath, ".html");

            var catalogs = report.GetCatalogStatsSnapshot().ToList();
            var tables = report.GetTableStatsSnapshot().ToList();
            var fatals = report.GetFatalsSnapshot();

            int catalogsTotal = catalogs.Count;
            int catalogsFailed = catalogs.Count(c => c.Status == "Failed");
            int catalogsSucceeded = catalogs.Count(c => c.Status == "Succeeded");
            long rowsInserted = tables.Sum(t => t.Inserted);
            long rowsSkipped = tables.Sum(t => t.Skipped);
            long totalSqlMs = tables.Sum(t => t.SqlMs);
            long totalAccessMs = tables.Sum(t => t.AccessMs);
            long slowestAccessMs = tables.Count > 0 ? tables.Max(t => t.AccessMs) : 0;
            double durationSeconds = ((report.FinishedAt ?? System.DateTime.Now) - report.StartedAt).TotalSeconds;
            var durationTs = System.TimeSpan.FromSeconds(durationSeconds);
            string durationText = string.Format(CultureInfo.InvariantCulture, "{0} שעות {1} דקות {2} שניות", (int)durationTs.TotalHours, durationTs.Minutes, durationTs.Seconds);

            bool hasErrors = catalogsFailed > 0 || fatals.Count > 0;
            bool hasWarnings = report.RowErrorCount > 0 || report.ImagesMissing > 0 || report.ImagesResizeFailed > 0 || rowsSkipped > 0;

            var sb = new StringBuilder();
            sb.Append(@"<!DOCTYPE html><html lang=""he"" dir=""rtl""><head><meta charset=""utf-8"">");
            sb.Append("<title>Offline Package Report - ").Append(H(report.CdName ?? report.AddKey)).Append("</title>");
            sb.Append(@"<style>
body{font-family:Segoe UI,Arial,sans-serif;margin:20px;background:#f5f6f8;color:#222;}
h1{margin:0 0 4px 0;} h2{margin-top:28px;border-bottom:2px solid #ccc;padding-bottom:4px;}
.cards{display:flex;flex-wrap:wrap;gap:12px;margin:16px 0;}
.card{background:#fff;border:1px solid #ddd;border-radius:8px;padding:12px 16px;min-width:150px;box-shadow:0 1px 2px rgba(0,0,0,.04);}
.card .lbl{font-size:12px;color:#666;text-transform:uppercase;letter-spacing:.5px;}
.card .val{font-size:22px;font-weight:600;}
.ok{color:#1b7f36;} .warn{color:#b57200;} .err{color:#b3261e;}
table{border-collapse:collapse;width:100%;background:#fff;box-shadow:0 1px 2px rgba(0,0,0,.04);}
th,td{border:1px solid #e0e0e0;padding:6px 8px;text-align:right;font-size:13px;}
th{background:#eef1f5;position:sticky;top:0;}
tr.bad td{background:#fdecea;} tr.warnrow td{background:#fff4e0;} tr.okrow td{background:#eaf7ee;}
.badge{display:inline-block;padding:2px 8px;border-radius:10px;font-size:12px;font-weight:600;}
.badge.ok{background:#e0f2e6;color:#1b7f36;} .badge.err{background:#fbdcdb;color:#b3261e;} .badge.warn{background:#fff1d4;color:#8a5a00;}
.small{color:#666;font-size:12px;}
footer{margin-top:24px;color:#888;font-size:12px;}
</style></head><body>");

            sb.Append("<h1>דוח הפקת Offline Package</h1>");
            sb.Append("<div class=\"small\">CD: <b>").Append(H(report.CdName)).Append("</b> · AddKey: <b>").Append(H(report.AddKey))
              .Append("</b> · הופק: ").Append(H(report.StartedAt.ToString("yyyy-MM-dd HH:mm:ss")))
              .Append(" · משך: ").Append(H(durationText)).Append("</div>");

            string overallCls = hasErrors ? "err" : (hasWarnings ? "warn" : "ok");
            string overallText = hasErrors ? "הסתיים עם כשלים" : (hasWarnings ? "הסתיים עם אזהרות" : "הסתיים בהצלחה");
            sb.Append("<div class=\"cards\">");
            sb.Append(Card("סטטוס", overallText, overallCls));
            sb.Append(Card("קטלוגים", catalogsSucceeded + "/" + catalogsTotal, catalogsFailed > 0 ? "err" : "ok"));
            sb.Append(Card("שגיאות שורה", report.RowErrorCount.ToString(), report.RowErrorCount > 0 ? "warn" : "ok"));
            sb.Append(Card("תמונות חסרות", report.ImagesMissing.ToString(), report.ImagesMissing > 0 ? "warn" : "ok"));
            sb.Append(Card("Resize נכשל", report.ImagesResizeFailed.ToString(), report.ImagesResizeFailed > 0 ? "warn" : "ok"));
            sb.Append(Card("שורות שהוכנסו", rowsInserted.ToString("N0"), "ok"));
            sb.Append(Card("זמן SQL כולל (שנ)", (totalSqlMs / 1000.0).ToString("F1", CultureInfo.InvariantCulture), "ok"));
            sb.Append(Card("זמן Access כולל (שנ)", (totalAccessMs / 1000.0).ToString("F1", CultureInfo.InvariantCulture), totalAccessMs > totalSqlMs ? "warn" : "ok"));
            sb.Append("</div>");

            // Catalogs
            sb.Append("<h2>קטלוגים</h2><table><thead><tr><th>Key</th><th>סטטוס</th><th>משך (שנ)</th><th>SQL (שנ)</th><th>Access (שנ)</th><th>שגיאה</th></tr></thead><tbody>");
            foreach (var c in catalogs)
            {
                string cls = c.Status == "Failed" ? "bad" : "okrow";
                string badge = c.Status == "Failed" ? "badge err" : "badge ok";
                sb.Append("<tr class=\"").Append(cls).Append("\"><td>").Append(H(c.CatalogKey))
                  .Append("</td><td><span class=\"").Append(badge).Append("\">").Append(H(c.Status)).Append("</span></td><td>")
                  .Append(c.DurationSeconds.ToString("F1", CultureInfo.InvariantCulture))
                  .Append("</td><td>").Append((c.SqlMs / 1000.0).ToString("F1", CultureInfo.InvariantCulture))
                  .Append("</td><td>").Append((c.AccessMs / 1000.0).ToString("F1", CultureInfo.InvariantCulture))
                  .Append("</td><td>").Append(H(c.Error)).Append("</td></tr>");
            }
            sb.Append("</tbody></table>");

            // Images
            sb.Append("<h2>תמונות</h2><table><thead><tr><th>התבקשו</th><th>הועתקו</th><th>חסרות</th><th>שונו-גודל</th><th>Resize נכשל</th></tr></thead><tbody><tr>")
              .Append("<td>").Append(report.ImagesRequested).Append("</td>")
              .Append("<td>").Append(report.ImagesCopied).Append("</td>")
              .Append("<td class=\"").Append(report.ImagesMissing > 0 ? "warn" : "").Append("\">").Append(report.ImagesMissing).Append("</td>")
              .Append("<td>").Append(report.ImagesResized).Append("</td>")
              .Append("<td class=\"").Append(report.ImagesResizeFailed > 0 ? "err" : "").Append("\">").Append(report.ImagesResizeFailed).Append("</td>")
              .Append("</tr></tbody></table>");

            // Tables
            sb.Append("<h2>טבלאות</h2><div class=\"small\">שורות מודגשות בכתום = הכי איטיות (Access). אדום = Skipped>0.</div>");
            sb.Append("<table><thead><tr><th>Catalog</th><th>Table</th><th>Loaded</th><th>Inserted</th><th>Skipped</th><th>SQL (ms)</th><th>Access (ms)</th><th>rows/sec</th></tr></thead><tbody>");
            foreach (var t in tables.OrderByDescending(x => x.AccessMs))
            {
                string cls;
                if (t.Skipped > 0) cls = "bad";
                else if (slowestAccessMs > 0 && t.AccessMs >= slowestAccessMs / 2 && t.AccessMs > 500) cls = "warnrow";
                else if (t.Loaded > 0) cls = "okrow";
                else cls = "";
                long rowsPerSec = t.AccessMs > 0 ? (t.Inserted * 1000L / t.AccessMs) : 0;
                sb.Append("<tr class=\"").Append(cls).Append("\"><td>").Append(H(t.CatalogKey))
                  .Append("</td><td>").Append(H(t.Table))
                  .Append("</td><td>").Append(t.Loaded)
                  .Append("</td><td>").Append(t.Inserted)
                  .Append("</td><td>").Append(t.Skipped)
                  .Append("</td><td>").Append(t.SqlMs)
                  .Append("</td><td>").Append(t.AccessMs)
                  .Append("</td><td>").Append(rowsPerSec > 0 ? rowsPerSec.ToString("N0") : "-")
                  .Append("</td></tr>");
            }
            sb.Append("</tbody></table>");

            if (fatals.Count > 0)
            {
                sb.Append("<h2>אירועי Fatal</h2><ul>");
                foreach (var f in fatals) sb.Append("<li>").Append(H(f)).Append("</li>");
                sb.Append("</ul>");
            }

            sb.Append("<footer>נוצר על-ידי OfflinePackageGenerator · ")
              .Append("JSON: ").Append(H(Path.GetFileName(report.JsonPath)))
              .Append(" · CSV: ").Append(H(Path.GetFileName(report.CsvPath)))
              .Append("</footer></body></html>");

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            return path;
        }

        private static string Card(string label, string value, string cls)
        {
            return "<div class=\"card\"><div class=\"lbl\">" + H(label) + "</div><div class=\"val " + cls + "\">" + H(value) + "</div></div>";
        }

        private static string H(string v)
        {
            if (v == null) return "";
            return v.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
