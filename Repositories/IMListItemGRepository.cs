using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IMListItemGRepository : IRepository<MListItemG>
    {
        Task<MListItemG?> GetByListItemIdAsync(long id);
    }
}
