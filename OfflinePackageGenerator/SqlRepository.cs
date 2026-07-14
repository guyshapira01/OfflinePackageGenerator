using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;

namespace OfflinePackageGenerator
{
    internal sealed class SqlRepository
    {
        private readonly string _cs;
        public SqlRepository(string connectionString) { _cs = connectionString; }

        public async Task<List<CdListItem>> LoadCdListAsync()
        {
            var result = new List<CdListItem>();
            using (var con = new SqlConnection(_cs))
            {
                await con.OpenAsync();
                using (var cmd = new SqlCommand("SELECT PKEY, ISNULL(PCDNAME,'') AS PCDNAME FROM T_CAT_CD_DATA ORDER BY PCDNAME", con))
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    while (await r.ReadAsync())
                        result.Add(new CdListItem { Key = S(r[0]), Name = S(r[1]) });
                }
            }
            return result;
        }

        public async Task<CdDefinition> LoadCdAsync(string addKey)
        {
            using (var con = new SqlConnection(_cs))
            {
                await con.OpenAsync();
                var cd = await LoadCdHeader(con, addKey);
                if (cd == null) throw new InvalidOperationException($"CD with PKEY/AddKey '{addKey}' was not found in T_CAT_CD_DATA.");
                using (var cmd = new SqlCommand(@"SELECT cc.PKEY, cc.PCATALOGID, ISNULL(c.PHEBDESC,'') PHEBDESC
FROM T_CAT_CD_CATALOG cc LEFT JOIN T_CAT_CATALOG c ON c.PKEY=cc.PKEY WHERE cc.PCDKEY=@key ORDER BY cc.PKEY", con))
                {
                    cmd.Parameters.Add("@key", SqlDbType.VarChar, 50).Value = addKey;
                    using (var r = await cmd.ExecuteReaderAsync()) while (await r.ReadAsync()) cd.Catalogs.Add(new CatalogDefinition { Key = S(r[0]), CatalogId = S(r[1]), HebrewDescription = S(r[2]) });
                }
                if (cd.Catalogs.Count == 0) throw new InvalidOperationException("No catalogs are assigned to the selected CD.");
                return cd;
            }
        }

        private static async Task<CdDefinition> LoadCdHeader(SqlConnection con, string key)
        {
            using (var cmd = new SqlCommand("SELECT PKEY,PCDNUMBER,PCDNAME,PCDCOMMENT,PSECURITY FROM T_CAT_CD_DATA WHERE PKEY=@key", con))
            {
                cmd.Parameters.Add("@key", SqlDbType.VarChar, 50).Value = key;
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    if (!await r.ReadAsync()) return null;
                    return new CdDefinition { Key = S(r[0]), Number = S(r[1]), Name = S(r[2]), Comment = S(r[3]), Security = S(r[4]) };
                }
            }
        }

        public async Task<DataTable> QueryAsync(string sql, IDictionary<string, object> args = null)
        {
            var r = await QueryTimedAsync(sql, args);
            return r.Table;
        }

        public async Task<int> GetCatalogCountForCdAsync(string cdKey)
        {
            if (string.IsNullOrEmpty(cdKey)) return 0;
            using (var con = new SqlConnection(_cs))
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM T_CAT_CD_CATALOG WHERE PCDKEY=@key", con))
            {
                cmd.Parameters.Add("@key", SqlDbType.VarChar, 50).Value = cdKey;
                await con.OpenAsync();
                var obj = await cmd.ExecuteScalarAsync();
                if (obj == null || obj == DBNull.Value) return 0;
                return Convert.ToInt32(obj);
            }
        }

        public async Task<TimedQuery> QueryTimedAsync(string sql, IDictionary<string, object> args = null)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            using (var con = new SqlConnection(_cs)) using (var cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 0;
                if (args != null) foreach (var p in args) cmd.Parameters.AddWithValue(p.Key, p.Value ?? DBNull.Value);
                await con.OpenAsync();
                using (var r = await cmd.ExecuteReaderAsync())
                {
                    var t = new DataTable();
                    t.Load(r);
                    sw.Stop();
                    return new TimedQuery { Table = t, ElapsedMs = sw.ElapsedMilliseconds };
                }
            }
        }

        internal struct TimedQuery { public DataTable Table; public long ElapsedMs; }
        internal sealed class CdListItem { public string Key; public string Name; public override string ToString() => string.IsNullOrEmpty(Name) ? Key : Name; }
        private static string S(object o) => o == null || o == DBNull.Value ? string.Empty : Convert.ToString(o);
    }
}
