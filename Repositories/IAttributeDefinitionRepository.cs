using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public interface IAttributeDefinitionRepository : IRepository<AttributeDefinition>
    {
        Task<AttributeDefinition?> GetByCodeAsync(string attrCd);
        Task<IEnumerable<AttributeDefinition>> GetAllAttrDefinitionAsync();


    }
}
