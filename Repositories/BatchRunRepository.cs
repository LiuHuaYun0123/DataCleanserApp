using Dapper;
using Npgsql;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class BatchRunRepository : IBatchRunRepository
    {
        private readonly string _connectionString;

        public BatchRunRepository(string connectionString)
        {
            _connectionString = connectionString;
        }
         public async Task<BatchRun?> GetByBatchIdAsync(string batchId)
        {
            const string sql = @"
                SELECT
                    batch_id,
                    group_company_cd,
                    batch_status,
                    counts_json,
                    started_at,
                    finished_at,
                    upd_at
                FROM batch_run
                WHERE batch_id = @BatchId
                LIMIT 1;
            ";

            await using var conn = new NpgsqlConnection(_connectionString);
            return await conn.QueryFirstOrDefaultAsync<BatchRun>(sql, new { BatchId = batchId });
        }

        public Task<BatchRun?> GetByIdemKeyAsync(string idemKey) => throw new NotImplementedException();

        public async Task<IEnumerable<BatchRun>> GetAllAsync()
        {
            const string sql = @"
            SELECT
                batch_id AS BatchId,
                group_company_cd AS GroupCompanyCd
                FROM batch_run;
            ";

            await using var connection = new NpgsqlConnection(_connectionString);
            return await connection.QueryAsync<BatchRun>(sql);
        }

        public Task AddAsync(BatchRun entity) => throw new NotImplementedException();

        public Task UpdateAsync(BatchRun entity) => throw new NotImplementedException();

    }
}
