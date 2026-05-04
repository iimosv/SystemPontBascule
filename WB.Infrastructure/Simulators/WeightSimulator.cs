using WB.Application.Interfaces;

namespace WB.Infrastructure.Simulators;

// 👉 Simule une balance industrielle RS-232.
//    En production : lire le vrai port COM avec SerialPort.
//    Le comportement : le poids fluctue puis se stabilise — comme en vrai.
public class WeightSimulator : IWeightReader
{
    private readonly Random _random = new();
    private double _targetWeight;    // Le "vrai" poids du camion
    private double _currentWeight;   // La lecture actuelle (fluctue au début)
    private bool _isStabilizing;   // Est-on encore en train de stabiliser ?
    private DateTime _startTime;

    public void StartReading()
    {
        // Poids réaliste pour un conteneur 40' chargé : 20 à 32 tonnes
        _targetWeight = _random.Next(20000, 32000);
        _currentWeight = _random.Next(3000, 8000); // Commence bas (camion qui monte)
        _isStabilizing = true;
        _startTime = DateTime.Now;

        // Lance la simulation dans un thread séparé pour ne pas bloquer l'API
        Task.Run(SimulateStabilization);
    }

    public WeightReadingDto GetCurrentReading() => new(
        Math.Round(_currentWeight, 1),
        !_isStabilizing,
        DateTime.Now
    );

    public void Reset()
    {
        _currentWeight = 0;
        _targetWeight = 0;
        _isStabilizing = false;
    }

    // Simulation du comportement physique d'une balance
    private async Task SimulateStabilization()
    {
        while (_isStabilizing)
        {
            var diff = _targetWeight - _currentWeight;

            if (Math.Abs(diff) < 5)
            {
                // Poids atteint — on fixe la valeur finale
                _currentWeight = _targetWeight;
                _isStabilizing = false;
            }
            else
            {
                // Approche progressive + bruit (oscillations normales d'une balance)
                _currentWeight += diff * 0.12;
                _currentWeight += _random.Next(-30, 30); // Bruit réaliste
            }

            await Task.Delay(500); // Mise à jour toutes les 500ms
        }
    }
}