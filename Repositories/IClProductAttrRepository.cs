using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IClProductAttrRepository : IRepository<ClProductAttr>
    {
        Task<IEnumerable<ClProductAttr>> GetImportAttributesAsync(string batchId);
        Task UpdateProductAttrAsync(ClProductAttr entity);
    }
}
