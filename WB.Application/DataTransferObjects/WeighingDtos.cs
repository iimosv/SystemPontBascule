namespace WB.Application.DataTransferObjects;

// 👉 DTOs = Data Transfer Objects
//    Ce sont des objets "légers" qu'on envoie entre les couches.
//    On n'expose JAMAIS les entités Domain directement à l'API.
//    Pourquoi ? Pour contrôler exactement quelles données sortent du système.

// DTO retourné au client après un pesage réussi
public record WeighingResultDto(
    Guid Id,
    string OperationNumber,
    string TruckPlateNumber,
    string ContainerNumber,
    double GrossWeight,
    double TareWeight,
    double NetWeight,
    string OperationType,
    string Status,
    string? VGMNumber,
    bool IsSyncedToZodiac,
    string ClientName,
    string TicketFilePath
);

// DTO pour la liste des opérations (version résumée, moins de données)
public record WeighingListItemDto(
    Guid Id,
    string OperationNumber,
    DateTime Timestamp,
    string TruckPlateNumber,
    string ContainerNumber,
    double GrossWeight,
    string OperationType,
    string Status
);

// DTO pour le dashboard
public record DashboardStatsDto(
    int TotalToday,
    int ImportToday,
    int ExportToday,
    int CompletedToday,
    int CancelledToday,
    double TotalTonnageToday,
    int VGMIssuedToday,
    int ZodiacSyncedToday,
    List<WeighingListItemDto> LastFiveOperations
);

// DTO pour la recherche de conteneurs
public record ContainerSearchDto(
    string ContainerNumber,
    string OperationNumber,
    DateTime WeighingDate,
    double GrossWeight,
    double NetWeight,
    string OperationType,
    string ClientName,
    string Status,
    string? VGMNumber
);




### 📁 `WB.Application/DTOs/AuthDtos.cs`

```csharp
namespace WB.Application.DTOs;

// Ce que le client envoie pour se connecter
public record LoginRequestDto(
    string Username,
    string Password
);

// Ce que le serveur retourne après connexion réussie
public record LoginResponseDto(
    string Token,       // Le JWT token à utiliser pour toutes les requêtes suivantes
    string Username,
    string FullName,
    string Role,        // "Operator", "Commercial" ou "Admin"
    DateTime ExpiresAt  // Quand le token expire
);

// Pour créer un nouvel utilisateur (admin seulement)
public record CreateUserDto(
    string Username,
    string Password,
    string FullName,
    string Role,          // "Operator", "Commercial" ou "Admin"
    string WeighBridgeId  // "WB1" — à quel pont bascule est-il assigné
);
```

---

### 📁 `WB.Application/Interfaces/IZodiacService.cs`

```csharp
using WB.Application.DTOs;

namespace WB.Application.Interfaces;

// 👉 Interface du service Zodiac.
//    En production : connecté au vrai Zodiac via REST/SOAP.
//    En développement : ZodiacSimulator implémente cette interface.
//    On change de l'un à l'autre en changeant UNE ligne dans Program.cs.
public interface IZodiacService
{
    // Vérifie si un camion est autorisé et récupère les infos de son conteneur
    Task<TruckInfoDto?> GetTruckInfoAsync(string plateNumber);

    // Envoie le résultat du pesage au TOS
    Task<bool> SendWeighingResultAsync(WeighingResultDto result);

    // Crée un certificat VGM dans le TOS (pour Export)
    Task<string?> CreateVGMAsync(string containerNumber, double vgm, string method);
}

// DTO pour les infos retournées par Zodiac
public record TruckInfoDto(
    string PlateNumber,
    string DriverName,
    string CompanyName,
    bool IsAuthorized,
    string ContainerNumber,
    string ContainerType,
    string OperationType,   // Import ou Export
    string ClientCode,
    string ClientName,
    string BookingNumber,
    double TareWeight,
    double MaxGrossWeight
);