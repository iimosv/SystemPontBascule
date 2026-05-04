using WB.Application.DataTransferObjects;
using WB.Application.Interfaces;

namespace WB.Infrastructure.Simulators;

// 👉 Implémente IZodiacService — en utilisant des données en mémoire.
//    En production : remplacer par ZodiacRealConnector qui appelle la vraie API.
//    Le reste du code ne changera pas du tout.
public class ZodiacSimulator : IZodiacService
{
    private readonly Random _random = new();

    // Base de données fictive de camions autorisés
    private readonly List<TruckInfoDto> _authorizedTrucks = new()
    {
        new("12345-123-16", "Ahmed Benali",   "LOGISTRANS",     true,
            "MSCU1000047", "40HC", "Import", "CLI001", "MSC",    "BK20260405001", 3900, 30480),

        new("67890-456-16", "Mohamed Kaci",   "TRANSPORT SARL", true,
            "CMAU2000046", "40HC", "Export", "CLI002", "CMA CGM","BK20260405002", 3900, 30480),

        new("11111-789-31", "Karim Boudiaf",  "EXPRESS CARGO",  true,
            "MAEU3000045", "20",   "Import", "CLI003", "MAERSK", "BK20260405003", 2200, 24000),

        new("22222-321-09", "Sofiane Hadj",   "LOGISTRANS",     true,
            "COSU4000044", "40HC", "Export", "CLI001", "MSC",    "BK20260405004", 3900, 30480),

        new("33333-654-25", "Yacine Amrani",  "TRANSPORT SARL", true,
            "MSCU5000043", "40HC", "Import", "CLI004", "COSCO",  "BK20260405005", 3900, 30480),
    };

    public async Task<TruckInfoDto?> GetTruckInfoAsync(string plateNumber)
    {
        // Simuler un délai réseau réaliste (100 à 500ms)
        await Task.Delay(_random.Next(100, 500));

        // Chercher le camion dans notre liste
        return _authorizedTrucks
            .FirstOrDefault(t => t.PlateNumber == plateNumber);
    }

    public async Task<bool> SendWeighingResultAsync(WeighingResultDto result)
    {
        await Task.Delay(_random.Next(200, 600));
        // Simuler 98% de succès — 2% d'échec réseau (réaliste)
        return _random.Next(100) < 98;
    }

    public async Task<string?> CreateVGMAsync(
        string containerNumber,
        double vgm,
        string method)
    {
        await Task.Delay(_random.Next(200, 500));
        // Générer un numéro VGM réaliste
        var vgmNumber = $"VGM-DPW-{DateTime.Now:yyyyMMdd}-{_random.Next(1000, 9999)}";
        return vgmNumber;
    }
}