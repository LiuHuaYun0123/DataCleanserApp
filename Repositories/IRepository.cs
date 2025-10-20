using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProductDataIngestion.Repositories
{
    /// <summary>
    /// Generic repository contract for basic CRUD operations.
    /// T is expected to be a model/entity class.
    /// </summary>
    public interface IRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(long id);
        Task<IEnumerable<T>> GetAllAsync();
        Task AddAsync(T entity);
        Task UpdateAsync(T entity);
        Task DeleteAsync(T entity);
    }
}
