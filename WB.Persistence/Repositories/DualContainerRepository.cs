// WB.Persistence/Repositories/DualContainerRepository.cs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using WB.Domain.Entities;

namespace WB.Persistence.Repositories
{
    public class DualContainerRepository : IDualContainerRepository
    {
        private readonly ApplicationDbContext _context;

        public DualContainerRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DualContainerOperation?> GetByIdAsync(Guid id)
            => await _context.DualContainerOperations.FindAsync(id);

        public async Task<DualContainerOperation?> GetByOperationNumberAsync(string operationNumber)
            => await _context.DualContainerOperations
                .FirstOrDefaultAsync(o => o.OperationNumber == operationNumber);

        public async Task<List<DualContainerOperation>> GetTodayOperationsAsync()
        {
            var today = DateTime.Today;
            return await _context.DualContainerOperations
                .Where(o => o.Timestamp.Date == today)
                .OrderByDescending(o => o.Timestamp)
                .ToListAsync();
        }

        public async Task<DualContainerOperation> AddAsync(DualContainerOperation operation)
        {
            await _context.DualContainerOperations.AddAsync(operation);
            return operation;
        }

        public async Task UpdateAsync(DualContainerOperation operation)
        {
            _context.DualContainerOperations.Update(operation);
            await Task.CompletedTask;
        }

        public async Task<int> SaveChangesAsync()
            => await _context.SaveChangesAsync();
    }
}