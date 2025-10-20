using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface ICategorySourceMapRepository : IRepository<CategorySourceMap>
    {
        Task<long?> FindByCategoryAsync(string attrCd, string? sourceId);
    }
}
