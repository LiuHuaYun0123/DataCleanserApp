using Dapper;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class AttributeDefinitionRepository : IAttributeDefinitionRepository
    {

        private readonly string _connectionString;
        public AttributeDefinitionRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<AttributeDefinition?> GetByCodeAsync(string attrCd)
        {
            const string sql = @"
                SELECT * FROM m_attr_definition 
                WHERE attr_cd = @AttrCd AND is_active = TRUE;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<AttributeDefinition>(sql, new { AttrCd = attrCd });
        }

        // 缓存のために全件取得するメソッド
        public async Task<IEnumerable<AttributeDefinition>> GetAllAttrDefinitionAsync()
        {
            const string sql = @"
                SELECT attr_cd,data_type,g_list_group_cd,target_table,target_column
                FROM m_attr_definition
                WHERE is_active = TRUE;
            ";

            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryAsync<AttributeDefinition>(sql);
        }

        public Task<IEnumerable<AttributeDefinition>> GetAllAsync() => throw new NotImplementedException();

        public Task AddAsync(AttributeDefinition entity) => throw new NotImplementedException();

        public Task DeleteAsync(AttributeDefinition entity) => throw new NotImplementedException();

        public Task<AttributeDefinition?> GetByIdAsync(long id) => throw new NotImplementedException();

        public Task UpdateAsync(AttributeDefinition entity) => throw new NotImplementedException();
    }
}
