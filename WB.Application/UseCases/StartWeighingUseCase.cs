using WB.Application.DTOs;
using WB.Application.DTOs.WB.Application.DTOs.WB.Application.Interfaces;
using WB.Application.Interfaces;
using WB.Domain.Common;
using WB.Domain.Entities;
using WB.Domain.Enums;
using WB.Persistence.Repositories;

namespace WB.Application.UseCases;

// 👉 LE Use Case le plus important du système.
//    Il orchestre les 7 étapes d'un pesage complet.
//    Chaque dépendance est une INTERFACE — pas une classe concrète.
//    C'est ce qui rend le code testable et les simulateurs remplaçables.
public class StartWeighingUseCase
{
    private readonly IWeighingRepository _repository;
    private readonly IWeightReader _weightReader;
    private readonly IZodiacService _zodiacService;

    public StartWeighingUseCase(
        IWeighingRepository repository,
        IWeightReader weightReader,
        IZodiacService zodiacService)
    {
        _repository = repository;
        _weightReader = weightReader;
        _zodiacService = zodiacService;
    }

    public async Task<Result<WeighingResultDto>> ExecuteAsync(
        string plateNumber,
        string operatorUsername)
    {
        // ── ÉTAPE 1 : Vérification autorisation dans Zodiac ──────────────────
        var truckInfo = await _zodiacService.GetTruckInfoAsync(plateNumber);

        if (truckInfo is null || !truckInfo.IsAuthorized)
            return Result<WeighingResultDto>.Failure(
                $"Camion {plateNumber} non autorisé. Accès refusé.");

        // ── ÉTAPE 2 : Créer l'opération en base de données ───────────────────
        var todayCount = await _repository.GetTodayCountAsync();

        var operation = new WeighingOperation
        {
            Id = Guid.NewGuid(),
            OperationNumber = GenerateOperationNumber(todayCount + 1),
            Timestamp = DateTime.Now,

            // Données du camion (viennent de Zodiac)
            TruckPlateNumber = plateNumber,
            DriverName = truckInfo.DriverName,
            TruckType = "External",

            // Données du conteneur (viennent de Zodiac)
            ContainerNumber = truckInfo.ContainerNumber,
            ContainerType = truckInfo.ContainerType,
            OperationType = truckInfo.OperationType,
            BookingNumber = truckInfo.BookingNumber,
            ClientCode = truckInfo.ClientCode,
            ClientName = truckInfo.ClientName,
            TareWeight = truckInfo.TareWeight,

            // Traçabilité
            OperatorUsername = operatorUsername,
            WeighBridgeId = "WB1",
            Status = OperationStatus.InProgress.ToString(),
            CreatedAt = DateTime.Now
        };

        await _repository.AddAsync(operation);
        await _repository.SaveAsync();

        // ── ÉTAPE 3 : Lancer le pesage ────────────────────────────────────────
        _weightReader.StartReading();

        // Attendre que la balance se stabilise (max 30 secondes)
        var stableReading = await WaitForStableWeightAsync(timeoutSeconds: 30);

        if (stableReading is null)
            return Result<WeighingResultDto>.Failure(
                "Timeout : la balance ne s'est pas stabilisée en 30 secondes.");

        // ── ÉTAPE 4 : Calculer les poids ──────────────────────────────────────
        operation.GrossWeight = stableReading.Weight;
        operation.TareWeight = truckInfo.TareWeight;
        operation.NetWeight = stableReading.Weight - truckInfo.TareWeight;
        operation.IsWeightStable = true;

        // Vérification de sécurité : le poids ne dépasse pas le maximum autorisé
        if (operation.GrossWeight > truckInfo.MaxGrossWeight)
            return Result<WeighingResultDto>.Failure(
                $"Surcharge détectée : {operation.GrossWeight}kg > max {truckInfo.MaxGrossWeight}kg");

        // ── ÉTAPE 5 : Générer VGM si Export ──────────────────────────────────
        if (operation.OperationType == OperationType.Export.ToString())
        {
            var vgmNumber = await _zodiacService.CreateVGMAsync(
                operation.ContainerNumber,
                operation.GrossWeight,
                operation.VGMMethod);

            if (vgmNumber is not null)
            {
                operation.VGMNumber = vgmNumber;
                operation.VGMDate = DateTime.Now;
            }
        }

        // ── ÉTAPE 6 : Synchroniser avec Zodiac ────────────────────────────────
        var dto = MapToDto(operation); // On crée le DTO avant d'envoyer à Zodiac
        var syncSuccess = await _zodiacService.SendWeighingResultAsync(dto);

        operation.IsSyncedToZodiac = syncSuccess;
        operation.ZodiacSyncDate = syncSuccess ? DateTime.Now : null;

        // ── ÉTAPE 7 : Finaliser ───────────────────────────────────────────────
        operation.Status = OperationStatus.Completed.ToString();
        operation.UpdatedAt = DateTime.Now;

        await _repository.UpdateAsync(operation);
        await _repository.SaveAsync();

        // On remet la balance à zéro pour le prochain camion
        _weightReader.Reset();

        return Result<WeighingResultDto>.Success(MapToDto(operation));
    }

    // ── Méthodes privées ──────────────────────────────────────────────────────

    // Attendre que le poids soit stable, avec timeout
    private async Task<WeightReadingDto?> WaitForStableWeightAsync(int timeoutSeconds)
    {
        var deadline = DateTime.Now.AddSeconds(timeoutSeconds);

        while (DateTime.Now < deadline)
        {
            var reading = _weightReader.GetCurrentReading();
            if (reading.IsStable) return reading;
            await Task.Delay(500); // Vérifier toutes les 500ms
        }

        return null; // Timeout
    }

    // Générer un numéro d'opération lisible : "WB1-20260405-048"
    private static string GenerateOperationNumber(int dailyCount) =>
        $"WB1-{DateTime.Now:yyyyMMdd}-{dailyCount:000}";

    // Convertir une entité Domain en DTO pour l'API
    private static WeighingResultDto MapToDto(WeighingOperation op) => new(
        op.Id, op.OperationNumber, op.TruckPlateNumber, op.ContainerNumber,
        op.GrossWeight, op.TareWeight, op.NetWeight, op.OperationType,
        op.Status, op.VGMNumber, op.IsSyncedToZodiac, op.ClientName,
        op.TicketFilePath ?? string.Empty
    );
}