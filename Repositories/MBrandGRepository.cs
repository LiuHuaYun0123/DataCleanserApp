using Dapper;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class MBrandGRepository : IMBrandGRepository
    {

        private readonly string _connectionString;
        public MBrandGRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<MBrandG?> GetByGBrandIdAsync(long id)
        {
            const string sql = @"
                SELECT g_brand_cd,g_brand_nm  
                FROM m_brand_g 
                WHERE g_brand_id = @Id
                AND is_active = TRUE;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<MBrandG>(sql, new { Id = id });
        }

        public Task<MBrandG?> GetByIdAsync(long id) => throw new NotImplementedException();
        public Task<IEnumerable<MBrandG>> GetAllAsync() => throw new NotImplementedException();
        public Task AddAsync(MBrandG entity) => throw new NotImplementedException();
        public Task DeleteAsync(MBrandG entity) => throw new NotImplementedException();
        public Task UpdateAsync(MBrandG entity) => throw new NotImplementedException();
    }
}
