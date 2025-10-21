using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IMBrandGRepository : IRepository<MBrandG>
    {
        Task<MBrandG?> GetByGBrandIdAsync(long id);
    }
}
