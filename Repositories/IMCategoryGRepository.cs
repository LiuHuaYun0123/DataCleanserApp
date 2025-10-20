using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IMCategoryGRepository : IRepository<MCategoryG>
    {
        Task<MCategoryG?> GetByIdAsync(long id);
    }
}
