// WB.Persistence/Repositories/IDualContainerRepository.cs

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WB.Domain.Entities;

namespace WB.Persistence.Repositories
{
    public interface IDualContainerRepository
    {
        Task<DualContainerOperation?> GetByIdAsync(Guid id);
        Task<DualContainerOperation?> GetByOperationNumberAsync(string operationNumber);
        Task<List<DualContainerOperation>> GetTodayOperationsAsync();
        Task<DualContainerOperation> AddAsync(DualContainerOperation operation);
        Task UpdateAsync(DualContainerOperation operation);
        Task<int> SaveChangesAsync();
    }
}