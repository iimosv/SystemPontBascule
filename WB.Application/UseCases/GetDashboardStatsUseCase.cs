using WB.Application.DTOs;
using WB.Persistence.Repositories;

namespace WB.Application.UseCases;

// 👉 Assemble toutes les statistiques pour le dashboard en un seul appel.
//    Le frontend Blazor appelle un seul endpoint au lieu de cinq.
public class GetDashboardStatsUseCase
{
    private readonly IWeighingRepository _repository;

    public GetDashboardStatsUseCase(IWeighingRepository repository)
    {
        _repository = repository;
    }

    public async Task<DashboardStatsDto> ExecuteAsync()
    {
        var todayOps = await _repository.GetTodayOperationsAsync();

        // On calcule tout depuis la liste — pas de requêtes SQL supplémentaires
        var stats = new DashboardStatsDto(
            TotalToday: todayOps.Count,
            ImportToday: todayOps.Count(o => o.OperationType == "Import"),
            ExportToday: todayOps.Count(o => o.OperationType == "Export"),
            CompletedToday: todayOps.Count(o => o.Status == "Completed"),
            CancelledToday: todayOps.Count(o => o.Status == "Cancelled"),
            TotalTonnageToday: todayOps.Where(o => o.Status == "Completed")
                                       .Sum(o => o.GrossWeight) / 1000, // En tonnes
            VGMIssuedToday: todayOps.Count(o => o.VGMNumber != null),
            ZodiacSyncedToday: todayOps.Count(o => o.IsSyncedToZodiac),
            LastFiveOperations: todayOps
                .Take(5)
                .Select(o => new WeighingListItemDto(
                    o.Id, o.OperationNumber, o.Timestamp,
                    o.TruckPlateNumber, o.ContainerNumber,
                    o.GrossWeight, o.OperationType, o.Status))
                .ToList()
        );

        return stats;
    }
}
