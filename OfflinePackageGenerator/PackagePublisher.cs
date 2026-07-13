using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace OfflinePackageGenerator
{
    internal sealed class PackagePublisher
    {
        private readonly AppConfiguration _cfg; private readonly SqlRepository _sql; private readonly FileLogger _log; private readonly ErrorReport _report;
        public PackagePublisher(AppConfiguration cfg, FileLogger log, ErrorReport report = null) { _cfg = cfg; _sql = new SqlRepository(cfg.SqlConnectionString); _log = log; _report = report; }

        public async Task<PublishResult> PublishAsync(string addKey, IProgress<PublishProgress> progress)
        {
            Report(progress, 2, "טוען נתוני CD וקטלוגים מ-SQL Server...");
            var cd = await _sql.LoadCdAsync(addKey); _log.Info($"CD {cd.Name}; catalogs={cd.Catalogs.Count}");
            if (_report != null) _report.CdName = cd.Name;
            string output = Path.Combine(_cfg.CdPath, SafeDirectoryName(cd.Name));
            Directory.CreateDirectory(output);
            if (!File.Exists(_cfg.EmptyMdbPath)) throw new FileNotFoundException("EmptyExport.mdb template was not found. Set [CD] OFFLINE_MDB in Linkware.ini.", _cfg.EmptyMdbPath);
            string mainMdb = Path.Combine(output, "OfflineCatalogs.mdb"); File.Copy(_cfg.EmptyMdbPath, mainMdb, true);

            Report(progress, 10, "יוצר מסד OfflineCatalogs.mdb...");
            int failedCatalogs = 0;
            using (var main = new AccessWriter(mainMdb, _cfg.AccessProvider, _log, _report))
            {
                await main.OpenAsync();
                await main.ExecuteAsync("DELETE FROM T_CAT_NODES_TMP"); await main.ExecuteAsync("DELETE FROM T_CAT_CATALOG_PKEYS_TMP");
                await InsertCdRows(main, cd);
                int index = 0;
                foreach (var catalog in cd.Catalogs)
                {
                    index++;
                    var catStats = _report?.GetCatalogStats(catalog.Key);
                    var startedAt = DateTime.Now;
                    Report(progress, 10 + index * 55 / cd.Catalogs.Count, $"מייצא קטלוג {index}/{cd.Catalogs.Count}: {catalog.HebrewDescription}");
                    string perPath = Path.Combine(output, catalog.Key + ".mdb");
                    try
                    {
                        File.Copy(_cfg.EmptyMdbPath, perPath, true);
                        using (var single = new AccessWriter(perPath, _cfg.AccessProvider, _log, _report))
                        {
                            await single.OpenAsync();
                            main.CurrentCatalogKey = catalog.Key;
                            single.CurrentCatalogKey = catalog.Key;
                            await ExportCatalogAsync(catalog, index, main, single);
                        }
                        if (catStats != null) { catStats.Status = "Succeeded"; catStats.DurationSeconds = (DateTime.Now - startedAt).TotalSeconds; }
                        _log.Info($"Catalog {catalog.Key} exported in {(DateTime.Now - startedAt).TotalSeconds:F1}s");
                    }
                    catch (Exception ex)
                    {
                        failedCatalogs++;
                        if (catStats != null) { catStats.Status = "Failed"; catStats.Error = ex.Message; catStats.DurationSeconds = (DateTime.Now - startedAt).TotalSeconds; }
                        _log.Error($"Catalog {catalog.Key} FAILED: {ex}");
                        _report?.AddFatal($"Catalog {catalog.Key} failed: {ex.Message}");
                        // Continue with next catalog – one failure must not abort the whole CD.
                    }
                }
                await main.ExecuteAsync("INSERT INTO T_CAT_NODES (PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20) SELECT DISTINCT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 FROM T_CAT_NODES_TMP");
                await main.ExecuteAsync("INSERT INTO T_CAT_CATALOG_PKEYS SELECT DISTINCT * FROM T_CAT_CATALOG_PKEYS_TMP");
            }

            Report(progress, 72, "מאתר ומעתיק תמונות...");
            int imageCount = 0;
            try
            {
                var pictures = await LoadPictureFileNames(cd.Catalogs.Select(c => c.Key));
                var imageService = new ImageService(_cfg, _log, _report); imageService.CopyResizerTool(output);
                imageCount = await imageService.CopyAndResizeAsync(pictures, output);
            }
            catch (Exception ex)
            {
                _log.Error($"Image phase failed: {ex}");
                _report?.AddFatal("Image phase: " + ex.Message);
            }
            Report(progress, 92, "מעביר תמונות טקסט וקבצי עזר...");
            try { new TextImageService(_cfg).Transfer(output); }
            catch (Exception ex) { _log.Error($"Text-images phase failed: {ex}"); _report?.AddFatal("Text-images: " + ex.Message); }

            Report(progress, 100, failedCatalogs == 0 ? "ההפקה הסתיימה בהצלחה." : $"ההפקה הסתיימה עם {failedCatalogs} קטלוגים שנכשלו.");
            return new PublishResult { OutputDirectory = output, CatalogCount = cd.Catalogs.Count, ImageCount = imageCount, FailedCatalogs = failedCatalogs };
        }

        private async Task InsertCdRows(AccessWriter main, CdDefinition cd)
        {
            await main.ExecuteAsync($"INSERT INTO T_CAT_MAINOPTION (PCNAME,PCVALUE,PSITECODE) VALUES('CDNAME','{Q(cd.Name)}','a')");
            await main.ExecuteAsync($"INSERT INTO T_CAT_CD_DATA (PKEY,PCDNUMBER,PCDNAME,PCDCOMMENT,PSECURITY) VALUES('{Q(cd.Key)}','{Q(cd.Number)}','{Q(cd.Name)}','{Q(cd.Comment)}','{Q(cd.Security)}')");
            foreach (var c in cd.Catalogs) await main.ExecuteAsync($"INSERT INTO T_CAT_CD_CATALOG (PCDKEY,PCDNUMBER,PKEY,PCATALOGID) VALUES('{Q(cd.Key)}','{Q(cd.Number)}','{Q(c.Key)}','{Q(c.CatalogId)}')");
        }

        private async Task InsertReported(AccessWriter writer, string tableName, DataTable data, string catalogKey)
        {
            long loaded = data?.Rows.Count ?? 0;
            var res = await writer.InsertRowsAsync(tableName, data);
            var stats = _report?.GetTableStats(catalogKey, tableName);
            if (stats != null)
            {
                System.Threading.Interlocked.Add(ref stats.Loaded, loaded);
                System.Threading.Interlocked.Add(ref stats.Inserted, res.Inserted);
                System.Threading.Interlocked.Add(ref stats.Skipped, res.Skipped);
            }
            if (res.Skipped > 0) _log.Warn($"[{catalogKey}] {tableName}: inserted={res.Inserted}, skipped={res.Skipped}/{loaded}");
        }

        private async Task ExportCatalogAsync(CatalogDefinition catalog, int catalogIndex, AccessWriter main, AccessWriter single)
        {
            var nodes = await _sql.QueryAsync(@"WITH tree AS (
SELECT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 
FROM T_CAT_NODES WHERE PKEY=@key
UNION ALL 
SELECT n.PKEY,n.PPARENTKEY,n.POBJECTTYPE,n.PGLOBALSTATUS,n.PNPROP1,n.PNPROP2,n.PNPROP3,n.PNPROP4,n.PNPROP5,n.PNPROP6,n.PNPROP7,n.PNPROP8,n.PNPROP9,n.PNPROP10,n.PNPROP11,n.PNPROP12,n.PNPROP13,n.PNPROP14,n.PNPROP15,n.PNPROP16,n.PNPROP17,n.PNPROP18,n.PNPROP19,n.PNPROP20 
FROM T_CAT_NODES n JOIN tree t ON n.PPARENTKEY=t.PKEY)
SELECT * FROM tree OPTION (MAXRECURSION 0)", new Dictionary<string, object> { ["@key"] = catalog.Key });
            await InsertReported(main, "T_CAT_NODES_TMP", nodes, catalog.Key);
            await InsertReported(single, "T_CAT_NODES_TMP", nodes, catalog.Key);
            var pkeys = nodes.DefaultView.ToTable(false, "PKEY", "PPARENTKEY", "POBJECTTYPE", "PGLOBALSTATUS"); pkeys.Columns.Add("PKEYCATALOG", typeof(string)); foreach (DataRow r in pkeys.Rows) r["PKEYCATALOG"] = catalog.Key;
            await InsertReported(main, "T_CAT_CATALOG_PKEYS_TMP", pkeys, catalog.Key);
            await InsertReported(single, "T_CAT_CATALOG_PKEYS_TMP", pkeys, catalog.Key);

            var keys = nodes.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["PKEY"])).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();
            foreach (var map in TableMaps)
            {
                var data = await LoadMappedTable(map, catalog.Key, keys);
                if (map.Target == "T_CAT_CATALOG" && data.Columns.Contains("PIMPORTSTATUS")) foreach (DataRow r in data.Rows) r["PIMPORTSTATUS"] = catalogIndex;
                await InsertReported(main, map.Target, data, catalog.Key);
                await InsertReported(single, map.Target, data, catalog.Key);
            }
            await single.ExecuteAsync("INSERT INTO T_CAT_NODES (PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20) SELECT DISTINCT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 FROM T_CAT_NODES_TMP");
            await single.ExecuteAsync("INSERT INTO T_CAT_CATALOG_PKEYS SELECT DISTINCT * FROM T_CAT_CATALOG_PKEYS_TMP");
        }

        private async Task<DataTable> LoadMappedTable(TableMap map, string catalogKey, List<string> keys)
        {
            if (map.Filter == FilterKind.Catalog) 
            {
                try
                {
                    return await _sql.QueryAsync($"SELECT * FROM {map.Source} WHERE PKEYCATALOG=@catalog", new Dictionary<string, object>{{"@catalog", catalogKey}});
                }
                catch (Exception ex)
                {
                    _log.Error($"Failed to load table {map.Source} with Catalog filter: {ex.Message}");
                    return new DataTable();
                }
            }
            
            if (map.Filter == FilterKind.CatalogKey) 
            {
                try
                {
                    return await _sql.QueryAsync($"SELECT * FROM {map.Source} WHERE PKEY=@catalog", new Dictionary<string, object>{{"@catalog", catalogKey}});
                }
                catch (Exception ex)
                {
                    _log.Error($"Failed to load table {map.Source} with CatalogKey filter: {ex.Message}");
                    return new DataTable();
                }
            }
            
            if (keys.Count == 0) return new DataTable();
            
            var result = new DataTable();
            foreach (var chunk in keys.Select((v,i)=>new {v,i}).GroupBy(x=>x.i/500).Select(g=>g.Select(x=>x.v).ToList()))
            {
                var args = new Dictionary<string, object>(); var names = new List<string>();
                for (int i=0;i<chunk.Count;i++){ string n="@k"+i; names.Add(n); args[n]=chunk[i]; }
                
                // Use custom column if specified, otherwise use default
                string col;
                if (!string.IsNullOrEmpty(map.CustomColumn))
                {
                    col = map.CustomColumn;
                }
                else
                {
                    col = map.Filter == FilterKind.ParentKey ? "PPARENTKEY" : "PKEY";
                }
                
                DataTable t = null;
                bool success = false;
                
                // Try primary column name
                try
                {
                    t = await _sql.QueryAsync($"SELECT * FROM {map.Source} WHERE {col} IN ({string.Join(",",names)})", args);
                    success = true;
                }
                catch (Exception ex)
                {
                    _log.Error($"Failed to load table {map.Source} with column {col}: {ex.Message}");
                    
                    // Try alternative column names for ParentKey (only if no custom column specified)
                    if (map.Filter == FilterKind.ParentKey && string.IsNullOrEmpty(map.CustomColumn))
                    {
                        foreach (var altCol in new[] { "PKEYPARENT", "PKEY_PARENT", "PARENTKEY", "PARENT_KEY" })
                        {
                            try
                            {
                                _log.Info($"Trying alternative column: {altCol} for table {map.Source}");
                                t = await _sql.QueryAsync($"SELECT * FROM {map.Source} WHERE {altCol} IN ({string.Join(",",names)})", args);
                                _log.Info($"✓ Success with column {altCol} for table {map.Source}");
                                success = true;
                                break;
                            }
                            catch
                            {
                                // Continue to next alternative
                            }
                        }
                    }
                    
                    // If still failed, log and skip this table
                    if (!success)
                    {
                        _log.Error($"✗ Skipping table {map.Source} - no valid column found");
                    }
                }
                
                if (success && t != null)
                {
                    if (result.Columns.Count == 0) result = t.Clone();
                    foreach (DataRow r in t.Rows) result.ImportRow(r);
                }
            }
            return result;
        }

        private async Task<List<string>> LoadPictureFileNames1(IEnumerable<string> catalogKeys)
        {
            var result = new List<string>();
            foreach (var key in catalogKeys)
            {
                foreach (var table in new[]{"T_CAT_PICTURE_PROPERTY","T_CAT_PICTURE_PROPERTY_NEW"})
                {
                    var t = await _sql.QueryAsync($"SELECT PPICTUREKEY,PFILEEXTENSION FROM {table} WHERE PKEYCATALOG=@c", new Dictionary<string, object>{{"@c",key}});
                    foreach (DataRow r in t.Rows)
                    {
                        string n=Convert.ToString(r["PPICTUREKEY"]), ext=Convert.ToString(r["PFILEEXTENSION"]); if(!string.IsNullOrWhiteSpace(n)) result.Add(string.IsNullOrWhiteSpace(ext)||n.EndsWith(ext,StringComparison.OrdinalIgnoreCase)?n:n+ext);
                    }
                }
            }
            return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        private async Task<List<string>> LoadPictureFileNames(
    IEnumerable<string> catalogKeys)
        {
            var result = new List<string>();

            foreach (var key in catalogKeys)
            {
                foreach (var table in new[]
                {
            "T_CAT_PICTURE_PROPERTY",
            "T_CAT_PICTURE_PROPERTY_NEW"
        })
                {
                    var t = await _sql.QueryAsync(
                        $@"
                SELECT 
                    PPICTUREKEY,
                    PFILEEXTENSION
                FROM {table}
                WHERE PKEYCATALOG = @c",
                        new Dictionary<string, object>
                        {
                    { "@c", key }
                        });

                    foreach (DataRow row in t.Rows)
                    {
                        string pictureKey =
                            Convert.ToString(row["PPICTUREKEY"])?.Trim() ?? string.Empty;

                        if (string.IsNullOrWhiteSpace(pictureKey))
                            continue;

                        int extensionCode;

                        if (!int.TryParse(
                                Convert.ToString(row["PFILEEXTENSION"]),
                                out extensionCode))
                        {
                            // ערך לא תקין או ריק
                            continue;
                        }

                        string extension = extensionCode switch
                        {
                            0 => ".jpg",
                            1 => ".gif",
                            2 => ".tif",
                            3 => ".bmp",
                            _ => string.Empty
                        };

                        // קוד סיומת לא מוכר
                        if (string.IsNullOrEmpty(extension))
                            continue;

                        result.Add(pictureKey + extension);
                    }
                }
            }

            return result
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        private enum FilterKind { Key, ParentKey, Catalog, CatalogKey }
        private sealed class TableMap { 
            public string Source, Target; 
            public FilterKind Filter; 
            public string CustomColumn; // For special cases
            public TableMap(string s,string t,FilterKind f, string customCol = null){Source=s;Target=t;Filter=f;CustomColumn=customCol;} 
        }
        private static readonly TableMap[] TableMaps = {
            new TableMap("T_CAT_CATALOG","T_CAT_CATALOG",FilterKind.CatalogKey), new TableMap("T_CAT_FOLDER","T_CAT_FOLDER",FilterKind.Key), new TableMap("T_CAT_PAGE","T_CAT_PAGE",FilterKind.Key),
            new TableMap("T_CAT_PART","T_CAT_PART",FilterKind.Key), new TableMap("T_CAT_TEXT","T_CAT_TEXT",FilterKind.Key), new TableMap("T_CAT_STATUS","T_CAT_STATUS",FilterKind.Key),
            new TableMap("T_CAT_DOCUMENT_LABELS","T_CAT_DOCUMENT_LABELS",FilterKind.Catalog), new TableMap("T_CAT_PART_LABLES","T_CAT_PART_LABLES",FilterKind.Catalog),
            new TableMap("T_CAT_WINOBJECT","T_CAT_WINOBJECT",FilterKind.Key), new TableMap("T_CAT_MAKAT","T_CAT_MAKAT",FilterKind.ParentKey), new TableMap("T_CAT_VENDORS","T_CAT_VENDORS",FilterKind.ParentKey),
            new TableMap("T_CAT_LINK","T_CAT_LINK",FilterKind.Key), new TableMap("T_CAT_BIND_LINK","T_CAT_BIND_LINK",FilterKind.ParentKey, "PKEYLINK"), new TableMap("T_CAT_ARROW","T_CAT_ARROW",FilterKind.Key),
            new TableMap("T_CAT_POINT","T_CAT_POINT",FilterKind.ParentKey), new TableMap("T_CAT_PICTURE_PROPERTY","T_CAT_PICTURE_PROPERTY",FilterKind.Key), new TableMap("T_CAT_PICTURE_PROPERTY_NEW","T_CAT_PICTURE_PROPERTY_NEW",FilterKind.Key),
            new TableMap("T_CAT_SUB_PICTURE","T_CAT_SUB_PICTURE",FilterKind.ParentKey), new TableMap("T_CAT_SUB_TEXT","T_CAT_SUB_TEXT",FilterKind.ParentKey),
            new TableMap("T_CAT_OBJECTTYPES","T_CAT_OBJECTTYPES",FilterKind.Catalog)
        };
        private static string Q(string value) => (value ?? "").Replace("'", "''");
        private static string SafeDirectoryName(string value) { foreach (var c in Path.GetInvalidFileNameChars()) value=value.Replace(c,'_'); return value; }
        private static void Report(IProgress<PublishProgress> p,int percent,string message){ p?.Report(new PublishProgress{Percent=percent,Message=message}); }
    }
}
