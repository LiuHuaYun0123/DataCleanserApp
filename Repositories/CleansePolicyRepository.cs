using Dapper;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class CleansePolicyRepository : ICleansePolicyRepository
    {

        private readonly string _connectionString;
        public CleansePolicyRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<CleansePolicy?> GetByCodeAsync(string attrCd)
        {
            const string sql = @"
                SELECT data_type,step_no,matcher_kind,derive_from_attr_cds
                FROM m_attr_cleanse_policy 
                WHERE attr_cd = @AttrCd AND is_active = TRUE;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<CleansePolicy>(sql, new { AttrCd = attrCd });
        }

        public async Task<IEnumerable<CleansePolicy>> GetAllAsync()
        {
            const string sql = "SELECT * FROM m_attr_cleanse_policy WHERE is_active = TRUE;";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryAsync<CleansePolicy>(sql);
        }

        public Task AddAsync(CleansePolicy entity) => throw new NotImplementedException();
        public Task DeleteAsync(CleansePolicy entity) => throw new NotImplementedException();
        public Task<CleansePolicy?> GetByIdAsync(long id) => throw new NotImplementedException();
        public Task UpdateAsync(CleansePolicy entity) => throw new NotImplementedException();
    }
}
