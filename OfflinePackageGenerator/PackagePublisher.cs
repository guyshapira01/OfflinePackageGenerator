using System;
using System.Data.OleDb;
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

        // addKey: target CD to produce. Optional sourceAddKey can be provided in cfg (see MainForm) via environment.
        public async Task<PublishResult> PublishAsync(string addKey, IProgress<PublishProgress> progress, string sourceAddKey = null)
        {
            Report(progress, 2, "טוען נתוני CD וקטלוגים מ-SQL Server...");
            var cd = await _sql.LoadCdAsync(addKey); _log.Info($"CD {cd.Name}; catalogs={cd.Catalogs.Count}");
            CdDefinition sourceCd = null;
            if (!string.IsNullOrWhiteSpace(sourceAddKey))
            {
                sourceCd = await _sql.LoadCdAsync(sourceAddKey);
                _log.Info($"Source CD {sourceCd.Name}; catalogs={sourceCd.Catalogs.Count}");
            }

            // If a source CD was provided for partial publish, validate that every catalog
            // in the target CD exists in the source CD. If not, abort with a clear error.
            if (sourceCd != null)
            {
                var sourceKeys = new HashSet<string>(sourceCd.Catalogs.Select(c => c.Key), StringComparer.OrdinalIgnoreCase);
                var missing = cd.Catalogs.Where(c => !sourceKeys.Contains(c.Key)).ToList();
                if (missing.Count > 0)
                {
                    // Simple, non-scary message and abort so user can pick a correct source and try again
                    var msg = "CD מקור לא תואם ליעד. בחר CD מקור התואם לקטלוגים שביעד ונסה שוב.";
                    _log.Warn(msg);
                    throw new InvalidOperationException(msg);
                }
            }
            if (_report != null) _report.CdName = cd.Name;
            string output = Path.Combine(_cfg.CdPath, SafeDirectoryName(cd.Name));
            Directory.CreateDirectory(output);
            if (!File.Exists(_cfg.EmptyMdbPath)) throw new FileNotFoundException("EmptyExport.mdb template was not found. Set [CD] OFFLINE_MDB in Linkware.ini.", _cfg.EmptyMdbPath);

            // If a source CD is provided, copy its main OfflineCatalogs.mdb into the target output
            bool mergeIntoMain = string.IsNullOrWhiteSpace(sourceCd?.Key);
            string mainMdb = Path.Combine(output, "OfflineCatalogs.mdb");
            if (!mergeIntoMain)
            {
                // Always reconstruct a full main MDB from the source CD catalogs
                var sourceDir = Path.Combine(_cfg.CdPath, SafeDirectoryName(sourceCd.Name));
                File.Copy(_cfg.EmptyMdbPath, mainMdb, true);
                using (var mainBuilder = new AccessWriter(mainMdb, _cfg.AccessProvider, _log, _report))
                {
                    await mainBuilder.OpenAsync();
                    await mainBuilder.ExecuteAsync("DELETE FROM T_CAT_NODES_TMP"); await mainBuilder.ExecuteAsync("DELETE FROM T_CAT_CATALOG_PKEYS_TMP");
                    await InsertCdRows(mainBuilder, sourceCd);

                    var tempDir = Path.Combine(Path.GetTempPath(), "OfflinePackageGenerator", SafeDirectoryName(sourceCd.Name));
                    if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);
                    int idx = 0;
                    foreach (var catalog in sourceCd.Catalogs)
                    {
                        idx++;
                        string perPath = Path.Combine(tempDir, catalog.Key + ".mdb");
                        if (File.Exists(perPath)) File.Delete(perPath);
                        File.Copy(_cfg.EmptyMdbPath, perPath, true);
                        using (var single = new AccessWriter(perPath, _cfg.AccessProvider, _log, _report))
                        {
                            await single.OpenAsync();
                            single.CurrentCatalogKey = catalog.Key;
                            await ExportCatalogAsync(catalog, idx, single);
                        }

                        string quotedPerPath = perPath.Replace("'", "''");
                        foreach (var map in TableMaps)
                        {
                            try { await mainBuilder.ExecuteAsync($"INSERT INTO [{map.Target}] SELECT * FROM [{map.Target}] IN '{quotedPerPath}'"); }
                            catch (Exception ex) { _log.Warn($"Merge into reconstructed main failed for [{map.Target}] from {perPath}: {ex.Message}"); }
                        }
                        try { await mainBuilder.ExecuteAsync($"INSERT INTO T_CAT_NODES_TMP SELECT * FROM T_CAT_NODES_TMP IN '{quotedPerPath}'"); }
                        catch (Exception ex) { _log.Warn($"Merge T_CAT_NODES_TMP failed from {perPath}: {ex.Message}"); }
                        try { await mainBuilder.ExecuteAsync($"INSERT INTO T_CAT_CATALOG_PKEYS_TMP SELECT * FROM T_CAT_CATALOG_PKEYS_TMP IN '{quotedPerPath}'"); }
                        catch (Exception ex) { _log.Warn($"Merge T_CAT_CATALOG_PKEYS_TMP failed from {perPath}: {ex.Message}"); }
                    }

                    await mainBuilder.ExecuteAsync("INSERT INTO T_CAT_NODES (PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20) SELECT DISTINCT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 FROM T_CAT_NODES_TMP");
                    await mainBuilder.ExecuteAsync("INSERT INTO T_CAT_CATALOG_PKEYS SELECT DISTINCT * FROM T_CAT_CATALOG_PKEYS_TMP");
                }
                _log.Info($"Reconstructed main mdb from source CD catalogs for {sourceCd.Name}");
            }

            Report(progress, 10, "יוצר מסד OfflineCatalogs.mdb...");
            int failedCatalogs = 0;

            const int MaxParallelCatalogs = 20;
            var catalogGate = new System.Threading.SemaphoreSlim(MaxParallelCatalogs, MaxParallelCatalogs);
            var mergeGate = new System.Threading.SemaphoreSlim(1, 1);
            int completed = 0;
            int totalCats = cd.Catalogs.Count;

            AccessWriter main = null;
            if (mergeIntoMain)
            {
                // create main from empty template and prepare for merging
                File.Copy(_cfg.EmptyMdbPath, mainMdb, true);
                main = new AccessWriter(mainMdb, _cfg.AccessProvider, _log, _report);
                await main.OpenAsync();
                await main.ExecuteAsync("DELETE FROM T_CAT_NODES_TMP"); await main.ExecuteAsync("DELETE FROM T_CAT_CATALOG_PKEYS_TMP");
                await InsertCdRows(main, cd);
            }

            var catalogTasks = cd.Catalogs.Select((catalog, i) => Task.Run(async () =>
            {
                int index = i + 1;
                await catalogGate.WaitAsync().ConfigureAwait(false);
                try
                {
                    var catStats = _report?.GetCatalogStats(catalog.Key);
                    var startedAt = DateTime.Now;
                    string perPath = Path.Combine(output, catalog.Key + ".mdb");
                    try
                    {
                        File.Copy(_cfg.EmptyMdbPath, perPath, true);
                        using (var single = new AccessWriter(perPath, _cfg.AccessProvider, _log, _report))
                        {
                            await single.OpenAsync();
                            single.CurrentCatalogKey = catalog.Key;
                            await ExportCatalogAsync(catalog, index, single);
                        }

                        if (mergeIntoMain)
                        {
                            // Merge per-catalog mdb into the master mdb. Only one merge at a time
                            // because the master AccessWriter/OleDbConnection is not thread-safe.
                            await mergeGate.WaitAsync().ConfigureAwait(false);
                            try
                            {
                                main.CurrentCatalogKey = catalog.Key;
                                string quotedPerPath = perPath.Replace("'", "''");
                                foreach (var map in TableMaps)
                                {
                                    try
                                    {
                                        await main.ExecuteAsync($"INSERT INTO [{map.Target}] SELECT * FROM [{map.Target}] IN '{quotedPerPath}'");
                                    }
                                    catch (Exception mergeEx)
                                    {
                                        _log.Warn($"Merge into main failed for [{map.Target}] from {perPath}: {mergeEx.Message}");
                                    }
                                }
                                
                                // Pull final T_CAT_NODES/T_CAT_CATALOG_PKEYS from this catalog into main's TMP tables
                                try { await main.ExecuteAsync($"INSERT INTO T_CAT_NODES_TMP SELECT * FROM T_CAT_NODES IN '{quotedPerPath}'"); }
                                catch (Exception ex) { _log.Warn($"Merge T_CAT_NODES_TMP failed from {perPath}: {ex.Message}"); }
                                try { await main.ExecuteAsync($"INSERT INTO T_CAT_CATALOG_PKEYS_TMP SELECT * FROM T_CAT_CATALOG_PKEYS IN '{quotedPerPath}'"); }
                                catch (Exception ex) { _log.Warn($"Merge T_CAT_CATALOG_PKEYS_TMP failed from {perPath}: {ex.Message}"); }
                            }
                            finally { mergeGate.Release(); }
                        }

                        if (catStats != null) { catStats.Status = "Succeeded"; catStats.DurationSeconds = (DateTime.Now - startedAt).TotalSeconds; }
                        int done = System.Threading.Interlocked.Increment(ref completed);
                        // Compute overall percent for catalog processing and include it in the message
                        int percentForCatalogs = 10 + done * 55 / Math.Max(1, totalCats);
                        if (percentForCatalogs > 100) percentForCatalogs = 100;
                        Report(progress, percentForCatalogs, $"מייצא קטלוג {done}/{totalCats}: {catalog.HebrewDescription}");
                        _log.Info($"Catalog {catalog.Key} exported in {(DateTime.Now - startedAt).TotalSeconds:F1}s (sqlMs={catStats?.SqlMs ?? 0}, accessMs={catStats?.AccessMs ?? 0})");
                    }
                    catch (Exception ex)
                    {
                        System.Threading.Interlocked.Increment(ref failedCatalogs);
                        if (catStats != null) { catStats.Status = "Failed"; catStats.Error = ex.Message; catStats.DurationSeconds = (DateTime.Now - startedAt).TotalSeconds; }
                        _log.Error($"Catalog {catalog.Key} FAILED: {ex}");
                        _report?.AddFatal($"Catalog {catalog.Key} failed: {ex.Message}");
                        // Continue with next catalog – one failure must not abort the whole CD.
                    }
                }
                finally { catalogGate.Release(); }
            })).ToArray();

            await Task.WhenAll(catalogTasks);
            if (mergeIntoMain && main != null)
            {
                await main.ExecuteAsync("INSERT INTO T_CAT_NODES (PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20) SELECT DISTINCT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 FROM T_CAT_NODES_TMP");
                await main.ExecuteAsync("INSERT INTO T_CAT_CATALOG_PKEYS SELECT DISTINCT * FROM T_CAT_CATALOG_PKEYS_TMP");
                main.Dispose();
            }

            Report(progress, 72, "מאתר ומעתיק תמונות...");
            int imageCount = 0;
            try
            {
                // If a source CD is supplied, we only copy pictures for the target cd's catalogs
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

        private async Task InsertReported(AccessWriter writer, string tableName, DataTable data, string catalogKey, long sqlMs = 0)
        {
            long loaded = data?.Rows.Count ?? 0;
            var res = await writer.InsertRowsAsync(tableName, data);
            var stats = _report?.GetTableStats(catalogKey, tableName);
            if (stats != null)
            {
                System.Threading.Interlocked.Add(ref stats.Loaded, loaded);
                System.Threading.Interlocked.Add(ref stats.Inserted, res.Inserted);
                System.Threading.Interlocked.Add(ref stats.Skipped, res.Skipped);
                System.Threading.Interlocked.Add(ref stats.SqlMs, sqlMs);
                System.Threading.Interlocked.Add(ref stats.AccessMs, res.ElapsedMs);
            }
            var catStats = _report?.GetCatalogStats(catalogKey);
            if (catStats != null)
            {
                System.Threading.Interlocked.Add(ref catStats.SqlMs, sqlMs);
                System.Threading.Interlocked.Add(ref catStats.AccessMs, res.ElapsedMs);
            }
            if (res.Skipped > 0) _log.Warn($"[{catalogKey}] {tableName}: inserted={res.Inserted}, skipped={res.Skipped}/{loaded} sqlMs={sqlMs} accessMs={res.ElapsedMs}");
        }

        private async Task ExportCatalogAsync(CatalogDefinition catalog, int catalogIndex, AccessWriter single)
        {
            var nodesTimed = await _sql.QueryTimedAsync(@"WITH tree AS (
SELECT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 
FROM T_CAT_NODES WHERE PKEY=@key
UNION ALL 
SELECT n.PKEY,n.PPARENTKEY,n.POBJECTTYPE,n.PGLOBALSTATUS,n.PNPROP1,n.PNPROP2,n.PNPROP3,n.PNPROP4,n.PNPROP5,n.PNPROP6,n.PNPROP7,n.PNPROP8,n.PNPROP9,n.PNPROP10,n.PNPROP11,n.PNPROP12,n.PNPROP13,n.PNPROP14,n.PNPROP15,n.PNPROP16,n.PNPROP17,n.PNPROP18,n.PNPROP19,n.PNPROP20 
FROM T_CAT_NODES n JOIN tree t ON n.PPARENTKEY=t.PKEY)
SELECT * FROM tree OPTION (MAXRECURSION 0)", new Dictionary<string, object> { ["@key"] = catalog.Key });
            var nodes = nodesTimed.Table;
            // TMP tables live only in the per-catalog mdb here – the master mdb pulls them
            // in later via INSERT ... IN 'file.mdb' under the merge lock.
            await InsertReported(single, "T_CAT_NODES_TMP", nodes, catalog.Key, nodesTimed.ElapsedMs);
            var pkeys = nodes.DefaultView.ToTable(false, "PKEY", "PPARENTKEY", "POBJECTTYPE", "PGLOBALSTATUS"); pkeys.Columns.Add("PKEYCATALOG", typeof(string)); foreach (DataRow r in pkeys.Rows) r["PKEYCATALOG"] = catalog.Key;
            await InsertReported(single, "T_CAT_CATALOG_PKEYS_TMP", pkeys, catalog.Key);

            var keys = nodes.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["PKEY"])).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().ToList();

            // Fire all mapped SQL queries in parallel. Each opens its own SqlConnection, so they do not share state.
            var loadTasks = TableMaps.Select(m => LoadMappedTableTimed(m, catalog.Key, keys)).ToArray();
            var loadedResults = await Task.WhenAll(loadTasks);

            for (int i = 0; i < TableMaps.Length; i++)
            {
                var map = TableMaps[i];
                var loaded = loadedResults[i];
                var data = loaded.Table;
                if (map.ExcludeColumns != null && data.Columns.Count > 0)
                {
                    var toRemove = data.Columns.Cast<DataColumn>().Where(c => map.ExcludeColumns.Contains(c.ColumnName)).Select(c => c.ColumnName).ToList();
                    foreach (var name in toRemove) data.Columns.Remove(name);
                }
                if (map.Target == "T_CAT_CATALOG" && data.Columns.Contains("PIMPORTSTATUS")) foreach (DataRow r in data.Rows) r["PIMPORTSTATUS"] = catalogIndex;
                await InsertReported(single, map.Target, data, catalog.Key, loaded.ElapsedMs);
            }
            
            // Move TMP data to final tables in single MDB (must happen BEFORE merge to main)
            await single.ExecuteAsync("INSERT INTO T_CAT_NODES (PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20) SELECT DISTINCT PKEY,PPARENTKEY,POBJECTTYPE,PGLOBALSTATUS,PNPROP1,PNPROP2,PNPROP3,PNPROP4,PNPROP5,PNPROP6,PNPROP7,PNPROP8,PNPROP9,PNPROP10,PNPROP11,PNPROP12,PNPROP13,PNPROP14,PNPROP15,PNPROP16,PNPROP17,PNPROP18,PNPROP19,PNPROP20 FROM T_CAT_NODES_TMP");
            await single.ExecuteAsync("INSERT INTO T_CAT_CATALOG_PKEYS SELECT DISTINCT * FROM T_CAT_CATALOG_PKEYS_TMP");
        }

        private async Task<SqlRepository.TimedQuery> LoadMappedTableTimed(TableMap map, string catalogKey, List<string> keys)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var t = await LoadMappedTable(map, catalogKey, keys);
            sw.Stop();
            return new SqlRepository.TimedQuery { Table = t, ElapsedMs = sw.ElapsedMilliseconds };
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
                try
                {
                    t = await _sql.QueryAsync($"SELECT * FROM {map.Source} WHERE {col} IN ({string.Join(",",names)})", args);
                }
                catch (Exception ex)
                {
                    _log.Error($"Failed to load table {map.Source} with column {col}: {ex.Message}");
                    continue;
                }

                if (t != null)
                {
                    if (result.Columns.Count == 0) result = t.Clone();
                    foreach (DataRow r in t.Rows) result.ImportRow(r);
                }
            }
            return result;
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
            public HashSet<string> ExcludeColumns; // Columns to drop from the loaded DataTable
            public TableMap(string s,string t,FilterKind f, string customCol = null, HashSet<string> exclude = null){Source=s;Target=t;Filter=f;CustomColumn=customCol;ExcludeColumns=exclude;} 
        }
        private static readonly HashSet<string> PartExcludedProps = BuildPartExcludedProps();
        private static HashSet<string> BuildPartExcludedProps()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 11; i <= 110; i++) set.Add("PPROP" + i);
            return set;
        }
        private static readonly TableMap[] TableMaps = {
            new TableMap("T_CAT_CATALOG","T_CAT_CATALOG",FilterKind.CatalogKey), new TableMap("T_CAT_FOLDER","T_CAT_FOLDER",FilterKind.Key), new TableMap("T_CAT_PAGE","T_CAT_PAGE",FilterKind.Key),
            new TableMap("T_CAT_PART","T_CAT_PART",FilterKind.Key, null, PartExcludedProps), new TableMap("T_CAT_TEXT","T_CAT_TEXT",FilterKind.Key), new TableMap("T_CAT_STATUS","T_CAT_STATUS",FilterKind.Key),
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

        private int CountRowsInAccess(string mdbPath, string table)
        {
            try
            {
                var connStr = $"Provider={_cfg.AccessProvider};Data Source={mdbPath};Persist Security Info=False;";
                using (var con = new OleDbConnection(connStr))
                using (var cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.CommandText = $"SELECT COUNT(*) FROM {table}";
                    var obj = cmd.ExecuteScalar();
                    if (obj == null || obj == DBNull.Value) return 0;
                    return Convert.ToInt32(obj);
                }
            }
            catch (Exception ex)
            {
                _log?.Warn($"CountRowsInAccess failed for {mdbPath}.{table}: {ex.Message}");
                return 0;
            }
        }
    }
}
