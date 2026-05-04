namespace WB.Application.Interfaces;

// 👉 Interface pour la lecture du poids.
//    En production : lit le port RS-232.
//    En lab : WeightSimulator retourne des poids simulés.
public interface IWeightReader
{
    // Démarre une nouvelle lecture (camion monte sur la balance)
    void StartReading();

    // Retourne la lecture actuelle
    WeightReadingDto GetCurrentReading();

    // Remet à zéro
    void Reset();
}

public record WeightReadingDto(
    double Weight,     // Poids en kg
    bool IsStable,   // La lecture est-elle stable ?
    DateTime ReadAt
);