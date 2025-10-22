using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IMCleanseRuleSetRepository : IRepository<MCleanseRuleSet>
    {
        Task<MCleanseRuleSet?> GetByIdAsync(long ruleSetId);
        Task<IEnumerable<MCleanseRuleSet>> GetAllAsync();
    }
}
