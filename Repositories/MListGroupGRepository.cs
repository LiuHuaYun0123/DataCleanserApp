using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ProductDataIngestion.Models;

namespace ProductDataIngestion.Repositories
{
    public class MListGroupGRepository : IMListGroupGRepository
    {
        public Task AddAsync(MListGroupG entity) => throw new NotImplementedException();
        public Task DeleteAsync(MListGroupG entity) => throw new NotImplementedException();
        public Task<IEnumerable<MListGroupG>> GetAllAsync() => throw new NotImplementedException();
        public Task<MListGroupG?> GetByIdAsync(long id) => throw new NotImplementedException();
        public Task UpdateAsync(MListGroupG entity) => throw new NotImplementedException();
    }
}
