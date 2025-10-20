using Dapper;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class BrandSourceMapRepository : IBrandSourceMapRepository
    {

        private readonly string _connectionString;
        public BrandSourceMapRepository(string connectionString)
        {
            _connectionString = connectionString;
        }


        public async Task<long?> FindBySourceDataAsync(string? sourceId, string? sourceName)
        {
            const string sql = @"
                SELECT g_brand_id
                FROM brand_source_map
                WHERE 
                is_active = TRUE 
                AND source_brand_id = @SourceId 
                AND source_brand_nm = @SourceName;
            ";
            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<long?>(sql,
                            new { SourceId = sourceId, SourceName = sourceName });
        }
        public Task<IEnumerable<BrandSourceMap>> GetAllAsync() => throw new NotImplementedException();

        public Task AddAsync(BrandSourceMap entity) => throw new NotImplementedException();
        public Task DeleteAsync(BrandSourceMap entity) => throw new NotImplementedException();
        public Task<BrandSourceMap?> GetByIdAsync(long id) => throw new NotImplementedException();
        public Task UpdateAsync(BrandSourceMap entity) => throw new NotImplementedException();
    }
}
