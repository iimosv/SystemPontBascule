// WB.Infrastructure/Services/DualContainerWeighingService.cs

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using WB.Domain.Entities;
using WB.Infrastructure.Interfaces;
using WB.Infrastructure.Simulators;
using WB.Persistence.Repositories;

namespace WB.Infrastructure.Services
{
    /// <summary>
    /// Gère le workflow de pesage pour 2 conteneurs 20' sur un seul camion.
    ///
    /// PROCÉDURE (OPS23 Section B) :
    ///   Pesée 1 → camion + C1 + C2  (brut total)
    ///   Pesée 2 → camion + C2        (C1 déchargé → calcul poids brut C1)
    ///   Pesée 3 → camion vide        (C2 déchargé → calcul poids brut C2)
    ///
    ///   Poids brut C1 = Pesée1 - Pesée2
    ///   Poids brut C2 = Pesée2 - Pesée3
    ///   Poids net C1  = Poids brut C1 - Tare C1
    ///   Poids net C2  = Poids brut C2 - Tare C2
    /// </summary>
    public class DualContainerWeighingService : IDualContainerWeighingService
    {
        private readonly ILogger<DualContainerWeighingService> _logger;
        private readonly IDualContainerRepository _repository;
        private readonly IWeighingRepository _weighingRepository;
        private readonly WeightSimulator _weightSimulator;
        private readonly ZodiacSimulator _zodiacSimulator;

        public DualContainerWeighingService(
            ILogger<DualContainerWeighingService> logger,
            IDualContainerRepository repository,
            IWeighingRepository weighingRepository,
            WeightSimulator weightSimulator,
            ZodiacSimulator zodiacSimulator)
        {
            _logger = logger;
            _repository = repository;
            _weighingRepository = weighingRepository;
            _weightSimulator = weightSimulator;
            _zodiacSimulator = zodiacSimulator;
        }

        // ─────────────────────────────────────────────────────────────
        // ÉTAPE 1 : Initialiser l'opération + faire la 1ère pesée
        // ─────────────────────────────────────────────────────────────
        public async Task<DualWeighingResult> StartDualWeighingAsync(StartDualWeighingRequest request)
        {
            _logger.LogInformation("=== DUAL CONTAINER — PESÉE 1 (camion + C1 + C2) ===");

            // Vérification Zodiac pour le camion
            var truckAuth = await _zodiacSimulator.GetTruckAuthorizationAsync(request.TruckPlateNumber);
            if (truckAuth == null || !truckAuth.IsAuthorized)
            {
                return DualWeighingResult.Fail($"Camion {request.TruckPlateNumber} NON AUTORISÉ dans Zodiac.");
            }

            // Créer l'opération
            var operationCount = await _weighingRepository.GetTodayOperationsCountAsync();
            var operation = new DualContainerOperation
            {
                Id = Guid.NewGuid(),
                OperationNumber = $"{request.WeighBridgeId}-DUAL-{DateTime.Now:yyyyMMdd}-{operationCount + 1:000}",
                Timestamp = DateTime.Now,
                TruckPlateNumber = request.TruckPlateNumber,
                DriverName = truckAuth.DriverName,
                TruckType = request.TruckType,

                Container1Number = request.Container1Number,
                Container1SealNumber = request.Container1SealNumber,
                Container1BookingNumber = request.Container1BookingNumber,
                Container1ClientCode = request.Container1ClientCode,
                Container1ClientName = request.Container1ClientName,
                Container1TareWeight = request.Container1TareWeight,

                Container2Number = request.Container2Number,
                Container2SealNumber = request.Container2SealNumber,
                Container2BookingNumber = request.Container2BookingNumber,
                Container2ClientCode = request.Container2ClientCode,
                Container2ClientName = request.Container2ClientName,
                Container2TareWeight = request.Container2TareWeight,

                OperationType = request.OperationType,
                WeighBridgeId = request.WeighBridgeId,
                OperatorUsername = request.OperatorUsername,
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            // Pesée 1 : camion chargé C1 + C2
            _weightSimulator.SimulateNewTruck();
            await WaitForStabilization();
            var w1 = _weightSimulator.GetCurrentWeight();

            operation.Weighing1_TruckPlusC1PlusC2 = w1.GrossWeight;
            operation.Weighing1_Timestamp = DateTime.Now;
            operation.Weighing1_IsStable = w1.IsStable;
            operation.Status = "Weighing1Done";
            operation.UpdatedAt = DateTime.Now;

            await _repository.AddAsync(operation);
            await _repository.SaveChangesAsync();

            _logger.LogInformation($"Pesée 1 OK : {w1.GrossWeight} kg — Op: {operation.OperationNumber}");
            _weightSimulator.Reset();

            return DualWeighingResult.Success(
                operation,
                "Pesée 1 terminée. Camion peut aller décharger le conteneur 1. Appeler Pesée 2 ensuite.",
                step: 1
            );
        }

        // ─────────────────────────────────────────────────────────────
        // ÉTAPE 2 : Pesée après déchargement de C1 (camion + C2 seulement)
        // ─────────────────────────────────────────────────────────────
        public async Task<DualWeighingResult> RecordWeighing2Async(Guid operationId)
        {
            _logger.LogInformation("=== DUAL CONTAINER — PESÉE 2 (camion + C2) ===");

            var operation = await _repository.GetByIdAsync(operationId);
            if (operation == null)
                return DualWeighingResult.Fail("Opération introuvable.");

            if (operation.Status != "Weighing1Done")
                return DualWeighingResult.Fail($"Statut incorrect : {operation.Status}. Pesée 1 doit être faite d'abord.");

            // Pesée 2 : camion + C2 (C1 a été déchargé)
            _weightSimulator.SimulateNewTruck();
            await WaitForStabilization();
            var w2 = _weightSimulator.GetCurrentWeight();

            operation.Weighing2_TruckPlusC2 = w2.GrossWeight;
            operation.Weighing2_Timestamp = DateTime.Now;
            operation.Weighing2_IsStable = w2.IsStable;

            // ── Calcul poids brut conteneur 1 ──
            // Poids brut C1 = Pesée1 - Pesée2  (ce qu'on a retiré entre les deux)
            operation.Container1GrossWeight = operation.Weighing1_TruckPlusC1PlusC2
                                            - operation.Weighing2_TruckPlusC2;
            operation.Container1NetWeight = operation.Container1GrossWeight
                                            - operation.Container1TareWeight;

            operation.Status = "Weighing2Done";
            operation.UpdatedAt = DateTime.Now;

            await _repository.UpdateAsync(operation);
            await _repository.SaveChangesAsync();

            _logger.LogInformation(
                $"Pesée 2 OK : {w2.GrossWeight} kg | " +
                $"Poids brut C1={operation.Container1GrossWeight} kg | " +
                $"Net C1={operation.Container1NetWeight} kg"
            );
            _weightSimulator.Reset();

            return DualWeighingResult.Success(
                operation,
                $"Pesée 2 terminée. Poids brut C1 = {operation.Container1GrossWeight:F0} kg. " +
                "Camion peut aller décharger le conteneur 2. Appeler Pesée 3 ensuite.",
                step: 2
            );
        }

        // ─────────────────────────────────────────────────────────────
        // ÉTAPE 3 : Pesée finale camion vide → clôture de l'opération
        // ─────────────────────────────────────────────────────────────
        public async Task<DualWeighingResult> RecordWeighing3AndCompleteAsync(Guid operationId)
        {
            _logger.LogInformation("=== DUAL CONTAINER — PESÉE 3 (camion vide) + CLÔTURE ===");

            var operation = await _repository.GetByIdAsync(operationId);
            if (operation == null)
                return DualWeighingResult.Fail("Opération introuvable.");

            if (operation.Status != "Weighing2Done")
                return DualWeighingResult.Fail($"Statut incorrect : {operation.Status}. Pesée 2 doit être faite d'abord.");

            // Pesée 3 : camion vide
            _weightSimulator.SimulateNewTruck();
            await WaitForStabilization();
            var w3 = _weightSimulator.GetCurrentWeight();

            operation.Weighing3_TruckEmpty = w3.GrossWeight;
            operation.Weighing3_Timestamp = DateTime.Now;
            operation.Weighing3_IsStable = w3.IsStable;

            // ── Calcul poids brut conteneur 2 ──
            // Poids brut C2 = Pesée2 - Pesée3
            operation.Container2GrossWeight = operation.Weighing2_TruckPlusC2
                                            - operation.Weighing3_TruckEmpty;
            operation.Container2NetWeight = operation.Container2GrossWeight
                                            - operation.Container2TareWeight;

            // ── Génération VGM si export ──
            if (operation.OperationType == "Export")
            {
                operation.Container1VGMNumber = await _zodiacSimulator.CreateVGMAsync(new VGMDataDto
                {
                    ContainerNumber = operation.Container1Number,
                    VGM = operation.Container1GrossWeight,
                    Method = "Method1",
                    ResponsibleParty = "DP WORLD ALGIERS"
                });
                operation.Container1VGMDate = DateTime.Now;

                operation.Container2VGMNumber = await _zodiacSimulator.CreateVGMAsync(new VGMDataDto
                {
                    ContainerNumber = operation.Container2Number,
                    VGM = operation.Container2GrossWeight,
                    Method = "Method1",
                    ResponsibleParty = "DP WORLD ALGIERS"
                });
                operation.Container2VGMDate = DateTime.Now;
            }

            // ── Sync Zodiac pour les deux conteneurs ──
            var sync1 = await _zodiacSimulator.SaveWeighingAsync(new WeighingDataDto
            {
                ContainerNumber = operation.Container1Number,
                GrossWeight = operation.Container1GrossWeight,
                NetWeight = operation.Container1NetWeight,
                OperationType = operation.OperationType,
                WeighingDate = DateTime.Now
            });

            var sync2 = await _zodiacSimulator.SaveWeighingAsync(new WeighingDataDto
            {
                ContainerNumber = operation.Container2Number,
                GrossWeight = operation.Container2GrossWeight,
                NetWeight = operation.Container2NetWeight,
                OperationType = operation.OperationType,
                WeighingDate = DateTime.Now
            });

            operation.IsSyncedToZodiac = sync1 && sync2;
            operation.ZodiacSyncDate = DateTime.Now;
            operation.Status = "Completed";
            operation.UpdatedAt = DateTime.Now;

            await _repository.UpdateAsync(operation);
            await _repository.SaveChangesAsync();

            _logger.LogInformation(
                $"=== OPÉRATION DUAL TERMINÉE: {operation.OperationNumber} ===\n" +
                $"  C1: {operation.Container1Number} → brut={operation.Container1GrossWeight:F0} kg / net={operation.Container1NetWeight:F0} kg\n" +
                $"  C2: {operation.Container2Number} → brut={operation.Container2GrossWeight:F0} kg / net={operation.Container2NetWeight:F0} kg"
            );
            _weightSimulator.Reset();

            return DualWeighingResult.Success(
                operation,
                "Opération terminée. Les deux conteneurs pesés, VGM générés, Zodiac synchronisé.",
                step: 3
            );
        }

        // ─────────────────────────────────────────────────────────────
        // ANNULATION
        // ─────────────────────────────────────────────────────────────
        public async Task<bool> CancelAsync(Guid operationId, string reason)
        {
            var operation = await _repository.GetByIdAsync(operationId);
            if (operation == null || operation.Status == "Completed") return false;

            operation.Status = "Cancelled";
            operation.UpdatedAt = DateTime.Now;
            await _repository.UpdateAsync(operation);
            await _repository.SaveChangesAsync();

            _weightSimulator.Reset();
            _logger.LogWarning($"Op DUAL {operation.OperationNumber} annulée : {reason}");
            return true;
        }

        // ─────────────────────────────────────────────────────────────
        // Helper
        // ─────────────────────────────────────────────────────────────
        private async Task WaitForStabilization(int timeoutSeconds = 30)
        {
            var start = DateTime.Now;
            while ((DateTime.Now - start).TotalSeconds < timeoutSeconds)
            {
                if (_weightSimulator.GetCurrentWeight().IsStable) return;
                await Task.Delay(500);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────
    // DTOs internes au service
    // ─────────────────────────────────────────────────────────────────
    public class StartDualWeighingRequest
    {
        public string TruckPlateNumber { get; set; } = string.Empty;
        public string TruckType { get; set; } = "External";

        // Conteneur 1
        public string Container1Number { get; set; } = string.Empty;
        public string Container1SealNumber { get; set; } = string.Empty;
        public string Container1BookingNumber { get; set; } = string.Empty;
        public string Container1ClientCode { get; set; } = string.Empty;
        public string Container1ClientName { get; set; } = string.Empty;
        public double Container1TareWeight { get; set; } = 2200; // tare standard 20'

        // Conteneur 2
        public string Container2Number { get; set; } = string.Empty;
        public string Container2SealNumber { get; set; } = string.Empty;
        public string Container2BookingNumber { get; set; } = string.Empty;
        public string Container2ClientCode { get; set; } = string.Empty;
        public string Container2ClientName { get; set; } = string.Empty;
        public double Container2TareWeight { get; set; } = 2200;

        public string OperationType { get; set; } = "Export";
        public string WeighBridgeId { get; set; } = "WB2";
        public string OperatorUsername { get; set; } = "Admin";
    }

    public class DualWeighingResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public int CurrentStep { get; set; }
        public DualContainerOperation? Operation { get; set; }
        public string? ErrorDetails { get; set; }

        public static DualWeighingResult Success(DualContainerOperation op, string msg, int step) =>
            new() { IsSuccess = true, Operation = op, Message = msg, CurrentStep = step };

        public static DualWeighingResult Fail(string error) =>
            new() { IsSuccess = false, ErrorDetails = error, Message = error };
    }
}