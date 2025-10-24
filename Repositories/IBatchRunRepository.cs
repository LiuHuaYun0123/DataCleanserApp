using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IBatchRunRepository
    {
        Task<BatchRun?> GetByBatchIdAsync(string batchId);
        Task<BatchRun?> GetByIdemKeyAsync(string idemKey);
        Task<IEnumerable<BatchRun>> GetAllAsync();
        Task AddAsync(BatchRun entity);
        Task UpdateAsync(BatchRun entity);
    }
}
