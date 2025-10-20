using Dapper;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class MCompanyRepository : IMCompanyRepository
    {

        private readonly string _connectionString;
        public MCompanyRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<MCompany?> FindBySourceDataAsync(string? SourceId)
        {
            const string sql = @"
                SELECT group_company_id FROM m_company
                WHERE 
                    is_active = TRUE 
                    AND group_company_cd = @SourceId;
            ";

            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<MCompany>(sql, new { SourceId = SourceId});
        }
        
        public Task<IEnumerable<MCompany>> GetAllAsync() => throw new NotImplementedException();
        public Task AddAsync(MCompany entity) => throw new NotImplementedException();
        public Task DeleteAsync(MCompany entity) => throw new NotImplementedException();
        public Task<MCompany?> GetByIdAsync(long id) => throw new NotImplementedException();
        public Task UpdateAsync(MCompany entity) => throw new NotImplementedException();
    }
}
