// WB.Domain/Entities/DualContainerOperation.cs

using System;

namespace WB.Domain.Entities
{
    /// <summary>
    /// Représente une opération de pesage pour 2 conteneurs 20' sur un seul camion.
    /// Procédure officielle DPW Algiers OPS23 — Section B.
    /// 3 pesées nécessaires : brut total → tare partielle → tare finale.
    /// </summary>
    public class DualContainerOperation
    {
        public Guid Id { get; set; }
        public string OperationNumber { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }

        // ─── CAMION ───────────────────────────────────────────────
        public string TruckPlateNumber { get; set; } = string.Empty;
        public string DriverName { get; set; } = string.Empty;
        public string TruckType { get; set; } = "External";

        // ─── CONTENEUR 1 (N1 — position avant) ───────────────────
        public string Container1Number { get; set; } = string.Empty;
        public string Container1SealNumber { get; set; } = string.Empty;
        public string Container1BookingNumber { get; set; } = string.Empty;
        public string Container1ClientCode { get; set; } = string.Empty;
        public string Container1ClientName { get; set; } = string.Empty;

        // Poids conteneur 1 (kg)
        public double Container1GrossWeight { get; set; }   // calculé après pesée 2
        public double Container1TareWeight { get; set; }    // tare conteneur seul (depuis Zodiac)
        public double Container1NetWeight { get; set; }     // calculé

        // VGM conteneur 1 (export)
        public string? Container1VGMNumber { get; set; }
        public DateTime? Container1VGMDate { get; set; }

        // ─── CONTENEUR 2 (N2 — position arrière) ─────────────────
        public string Container2Number { get; set; } = string.Empty;
        public string Container2SealNumber { get; set; } = string.Empty;
        public string Container2BookingNumber { get; set; } = string.Empty;
        public string Container2ClientCode { get; set; } = string.Empty;
        public string Container2ClientName { get; set; } = string.Empty;

        // Poids conteneur 2 (kg)
        public double Container2GrossWeight { get; set; }   // calculé après pesée 3
        public double Container2TareWeight { get; set; }
        public double Container2NetWeight { get; set; }

        // VGM conteneur 2 (export)
        public string? Container2VGMNumber { get; set; }
        public DateTime? Container2VGMDate { get; set; }

        // ─── LES 3 PESÉES BRUTES ──────────────────────────────────
        /// <summary>Pesée 1 : camion + C1 + C2 (poids brut total)</summary>
        public double Weighing1_TruckPlusC1PlusC2 { get; set; }
        public DateTime? Weighing1_Timestamp { get; set; }
        public bool Weighing1_IsStable { get; set; }

        /// <summary>Pesée 2 : camion + C2 seulement (C1 déchargé)</summary>
        public double Weighing2_TruckPlusC2 { get; set; }
        public DateTime? Weighing2_Timestamp { get; set; }
        public bool Weighing2_IsStable { get; set; }

        /// <summary>Pesée 3 : camion vide (C2 déchargé)</summary>
        public double Weighing3_TruckEmpty { get; set; }
        public DateTime? Weighing3_Timestamp { get; set; }
        public bool Weighing3_IsStable { get; set; }

        // ─── OPÉRATION ────────────────────────────────────────────
        public string OperationType { get; set; } = "Export"; // généralement export pour VGM
        public string WeighBridgeId { get; set; } = "WB2";
        public string OperatorUsername { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        // Pending → Weighing1Done → Weighing2Done → Completed | Cancelled

        // ─── ZODIAC SYNC ──────────────────────────────────────────
        public bool IsSyncedToZodiac { get; set; }
        public DateTime? ZodiacSyncDate { get; set; }
        public string? ZodiacReferenceId { get; set; }

        // ─── DATES ────────────────────────────────────────────────
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}