using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IBrandSourceMapRepository : IRepository<BrandSourceMap>
    {
        Task<long?> FindBySourceDataAsync(string? sourceId, string? sourceLabel);
    }
}
