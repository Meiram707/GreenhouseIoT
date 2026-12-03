namespace GreenhouseIoT.Core.Simulation;

/// <summary>
/// Упрощённая модель физического состояния теплицы. Без реального железа это
/// единственный способ честно продемонстрировать замкнутый контур управления:
/// датчики читают значения отсюда, а включённые исполнительные механизмы
/// на эти значения реально влияют на следующем шаге симуляции.
/// </summary>
public class GreenhouseEnvironmentModel
{
    private readonly Random _rnd = new();

    public double Temperature { get; private set; } = 24.0;  // °C
    public double Humidity { get; private set; } = 55.0;     // %
    public double SoilMoisture { get; private set; } = 40.0; // %
    public double Light { get; private set; } = 300.0;       // лк (условные единицы)

    public bool FanOn { get; set; }
    public bool PumpOn { get; set; }
    public bool HeaterOn { get; set; }
    public bool GrowLightOn { get; set; }

    /// <summary>Один шаг моделирования: дрейф к базовым значениям + шум + эффект актуаторов.</summary>
    public void Tick()
    {
        Temperature += Drift(Temperature, 22.0, 0.15) + (HeaterOn ? 0.6 : 0) - (FanOn ? 0.5 : 0);
        Humidity += Drift(Humidity, 50.0, 0.3) + (FanOn ? -1.2 : 0) + (PumpOn ? 0.4 : 0);
        SoilMoisture += Drift(SoilMoisture, 35.0, 0.2) + (PumpOn ? 2.5 : -0.3);
        Light += Drift(Light, 250.0, 5.0) + (GrowLightOn ? 80 : 0);

        Temperature = Clamp(Temperature, -10, 55);
        Humidity = Clamp(Humidity, 0, 100);
        SoilMoisture = Clamp(SoilMoisture, 0, 100);
        Light = Clamp(Light, 0, 2000);
    }

    private double Drift(double current, double baseline, double noiseScale) =>
        (baseline - current) * 0.03 + (_rnd.NextDouble() - 0.5) * noiseScale;

    private static double Clamp(double v, double min, double max) => Math.Max(min, Math.Min(max, v));
}
