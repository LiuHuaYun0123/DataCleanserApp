using Dapper;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class MCategoryGRepository : IMCategoryGRepository
    {
        private readonly string _connectionString;
        public MCategoryGRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<MCategoryG?> GetByIdAsync(long id)
        {
            const string sql = @"
                SELECT g_category_cd,g_category_nm
                FROM m_category_g 
                WHERE g_category_id = @Id AND is_active = TRUE;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<MCategoryG>(sql, new { Id = id });
        }
        public Task AddAsync(MCategoryG entity) => throw new NotImplementedException();
        public Task DeleteAsync(MCategoryG entity) => throw new NotImplementedException();
        public Task<IEnumerable<MCategoryG>> GetAllAsync() => throw new NotImplementedException();
        public Task UpdateAsync(MCategoryG entity) => throw new NotImplementedException();
    }
}
