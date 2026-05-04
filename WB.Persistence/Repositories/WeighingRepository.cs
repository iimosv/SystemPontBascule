using Microsoft.EntityFrameworkCore;
using WB.Domain.Entities;

namespace WB.Persistence.Repositories;

// 👉 Implémentation concrète du contrat IWeighingRepository.
//    Tout le SQL (via EF Core) est ICI. Nulle part ailleurs dans l'app.
public class WeighingRepository : IWeighingRepository
{
    private readonly ApplicationDbContext _context;

    // 👉 Dependency Injection — le contexte est injecté, pas créé ici
    public WeighingRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<WeighingOperation?> GetByIdAsync(Guid id)
    {
        // FindAsync est optimisé — cherche d'abord dans le cache avant d'aller en BD
        return await _context.WeighingOperations.FindAsync(id);
    }

    public async Task<WeighingOperation?> GetByOperationNumberAsync(string operationNumber)
    {
        return await _context.WeighingOperations
            .FirstOrDefaultAsync(o => o.OperationNumber == operationNumber);
    }

    public async Task<List<WeighingOperation>> GetTodayOperationsAsync()
    {
        var today = DateTime.Today;
        return await _context.WeighingOperations
            .Where(o => o.Timestamp.Date == today)
            .OrderByDescending(o => o.Timestamp) // Les plus récentes en premier
            .ToListAsync();
    }

    public async Task<List<WeighingOperation>> GetOperationsAsync(
        DateTime? from,
        DateTime? to,
        string? searchTerm,
        string? operationType)
    {
        // AsQueryable() permet de construire la requête progressivement
        var query = _context.WeighingOperations.AsQueryable();

        // On ajoute des filtres uniquement s'ils sont fournis
        if (from.HasValue)
            query = query.Where(o => o.Timestamp >= from.Value);

        if (to.HasValue)
            query = query.Where(o => o.Timestamp <= to.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            // Recherche dans plusieurs champs à la fois
            query = query.Where(o =>
                o.TruckPlateNumber.Contains(searchTerm) ||
                o.ContainerNumber.Contains(searchTerm) ||
                o.OperationNumber.Contains(searchTerm) ||
                o.ClientName.Contains(searchTerm));

        if (!string.IsNullOrWhiteSpace(operationType))
            query = query.Where(o => o.OperationType == operationType);

        return await query
            .OrderByDescending(o => o.Timestamp)
            .ToListAsync();
    }

    public async Task<int> GetTodayCountAsync()
    {
        var today = DateTime.Today;
        return await _context.WeighingOperations
            .CountAsync(o => o.Timestamp.Date == today);
    }

    public async Task<WeighingOperation> AddAsync(WeighingOperation operation)
    {
        await _context.WeighingOperations.AddAsync(operation);
        return operation;
    }

    public Task UpdateAsync(WeighingOperation operation)
    {
        // EF Core détecte automatiquement les changements et génère le bon UPDATE SQL
        _context.WeighingOperations.Update(operation);
        return Task.CompletedTask;
    }

    public async Task SaveAsync()
    {
        // SaveChangesAsync exécute toutes les opérations en attente en une transaction
        await _context.SaveChangesAsync();
    }
}