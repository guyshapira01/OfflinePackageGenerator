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
            using (var con = new SqlConnection(_cs)) using (var cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 0;
                if (args != null) foreach (var p in args) cmd.Parameters.AddWithValue(p.Key, p.Value ?? DBNull.Value);
                await con.OpenAsync();
                using (var r = await cmd.ExecuteReaderAsync()) { var t = new DataTable(); t.Load(r); return t; }
            }
        }
        private static string S(object o) => o == null || o == DBNull.Value ? string.Empty : Convert.ToString(o);
    }
}
