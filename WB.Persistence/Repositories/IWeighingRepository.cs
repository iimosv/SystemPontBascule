using WB.Domain.Entities;

namespace WB.Persistence.Repositories;

// 👉 C'est le CONTRAT. Les autres couches dépendent de cette interface,
//    pas de la vraie implémentation.
//    Avantage : dans les tests, on peut créer un "faux" repository en 5 lignes.
public interface IWeighingRepository
{
    // Lecture
    Task<WeighingOperation?> GetByIdAsync(Guid id);
    Task<WeighingOperation?> GetByOperationNumberAsync(string operationNumber);
    Task<List<WeighingOperation>> GetTodayOperationsAsync();
    Task<List<WeighingOperation>> GetOperationsAsync(
                                       DateTime? from,
                                       DateTime? to,
                                       string? searchTerm,
                                       string? operationType);
    Task<int> GetTodayCountAsync();

    // Écriture
    Task<WeighingOperation> AddAsync(WeighingOperation operation);
    Task UpdateAsync(WeighingOperation operation);
    Task SaveAsync();
}