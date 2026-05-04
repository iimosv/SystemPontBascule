namespace WB.Domain
{
    internal class WeighingOperation
    {
        public Guid Id { get; set; }
        public string? OperationNumber { get; set; } = string.Empty;
        public DateTime Tampstamp { get; set; }


        // camion 
        public string TruckPlateNumber { get; set; } = string.Empty;
        public string TruckType { get; set; } = string.Empty;
        public string DriverName { get; set; } = string.Empty;

        // contenneur
        public string ContainerNumber { get; set; } = string.Empty;
        public string ContainerType { get; set; } = string.Empty;
        public string SealNumber { get; set; } = string.Empty;

        //poids 

        public double GrossWeight { get; set; }
        public double TareWeight { get; set; }
        public double NetWeight { get; set; }
        public bool isWeightStable { get; set; }
        // operation 
        public string OperationType { get; set; } = string.Empty;
        public string BookingNumber { get; set; } = string.Empty;
        public string ClientName { get; set; } = string.Empty;
        public string ClientNumber { get; set; } = string.Empty;
        // vgm 
        public string? VGMNumber { get; set; }
        public string? VGMMethod { get; set; }
        public DateTime? VGMDate { get; set; }

        // Accounting 
        public string OperatorName { get; set; } = string.Empty; // qui a fait le passage 
        public string PontBasculeID { get; set; } // quel wb a fait le pesage
        public string OperationStatus { get; set; }
        //synch Zodiac 
        public bool IsSyncedToZodiac { get; set; }  // tos est il informé 
        public DateTime? ZodiacSyncDate { get; set; }  // quand on a fait le synch
        public string? ZodiacReferenceId { get; set; }  // ref retournée par tos 

        // ticket pdf 
        public string TicketFilePath { get; set; } // chemin du ticket pdf généré
        public string TicketQrCode { get; set; }  // QR code du ticket pour vérification
        // Dates systeme 
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
