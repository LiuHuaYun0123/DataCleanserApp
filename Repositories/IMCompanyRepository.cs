using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IMCompanyRepository : IRepository<MCompany>
    {
        Task<MCompany?> FindBySourceDataAsync(string? SourceId);
    }
}
