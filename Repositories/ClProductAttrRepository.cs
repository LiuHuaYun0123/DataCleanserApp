using Dapper;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class ClProductAttrRepository : IClProductAttrRepository
    {
        private readonly string _connectionString;

        public ClProductAttrRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<IEnumerable<ClProductAttr>> GetImportAttributesAsync()
        {
            const string sql = @"
                SELECT 
                    batch_id,
                    temp_row_id,
                    attr_cd,
                    attr_seq,
                    source_id,
                    source_label,
                    source_raw
                FROM cl_product_attr;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryAsync<ClProductAttr>(sql);
        }

        // クレンジングが完了した属性レコードをデータベースに更新します。
        public async Task UpdateProductAttrAsync(ClProductAttr entity)
        {
            // このSQL文は、クレンジング結果を格納するための主要な列をすべて更新します。
            const string sql = @"
                UPDATE cl_product_attr
                SET
                    value_cd = @ValueCd,
                    value_text = @ValueText,
                    value_num = @ValueNum,
                    value_date = @ValueDate,
                    g_list_item_id = @GListItemId,
                    cre_at = COALESCE(cre_at, now()),
                    upd_at = now()
                WHERE
                    temp_row_id = @TempRowId;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            await connection.ExecuteAsync(sql, entity);
        }

        public Task<IEnumerable<ClProductAttr>> GetAllAsync() => throw new NotImplementedException();
        public Task UpdateAsync(ClProductAttr entity) => throw new NotImplementedException();
        public Task AddAsync(ClProductAttr entity) => throw new NotImplementedException();
        public Task DeleteAsync(ClProductAttr entity) => throw new NotImplementedException();
        public Task<ClProductAttr?> GetByIdAsync(long id) => throw new NotImplementedException();
    }
}
