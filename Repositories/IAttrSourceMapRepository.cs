using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IAttrSourceMapRepository : IRepository<AttrSourceMap>
    {
        Task<long?> FindBySourceDataAsync(string? sourceId, string? sourceName);
    }
}
