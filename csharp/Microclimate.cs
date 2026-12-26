#nullable enable

namespace GreenhouseSystem;

public sealed class Microclimate
{
    private const double TempTolerance = 2.5;
    private const double HumidityTolerance = 7.0;
    private const double LightTolerance = 100.0;
    private const double FertilizerTolerance = 1.5;

    public double CurrentTemperature { get; private set; }
    public double TargetTemperature { get; private set; }
    public double CurrentHumidity { get; private set; }
    public double TargetHumidity { get; private set; }
    public double CurrentLight { get; private set; }
    public double TargetLight { get; private set; }
    public double CurrentFertilizer { get; private set; }
    public double TargetFertilizer { get; private set; }

    public Microclimate(
        double targetTemp,
        double targetHumidity,
        double targetLight,
        double targetFertilizer)
    {
        CurrentTemperature = targetTemp;
        TargetTemperature = targetTemp;
        CurrentHumidity = targetHumidity;
        TargetHumidity = targetHumidity;
        CurrentLight = targetLight;
        TargetLight = targetLight;
        CurrentFertilizer = targetFertilizer;
        TargetFertilizer = targetFertilizer;
    }

    public void UpdateReading(string parameter, double value)
    {
        switch (parameter)
        {
            case "temperature":
                CurrentTemperature = value;
                break;
            case "humidity":
                CurrentHumidity = value;
                break;
            case "light":
                CurrentLight = value;
                break;
            case "fertilizer":
                CurrentFertilizer = value;
                break;
            default:
                throw new GreenhouseException($"Неизвестный параметр микроклимата: {parameter}");
        }
    }

    public void SetTargetValues(
        double targetTemp,
        double targetHumidity,
        double targetLight,
        double targetFertilizer)
    {
        TargetTemperature = targetTemp;
        TargetHumidity = targetHumidity;
        TargetLight = targetLight;
        TargetFertilizer = targetFertilizer;
    }

    public Dictionary<string, double> CalculateDeviations() => new()
    {
        ["temperature"] = CurrentTemperature - TargetTemperature,
        ["humidity"] = CurrentHumidity - TargetHumidity,
        ["light"] = CurrentLight - TargetLight,
        ["fertilizer"] = CurrentFertilizer - TargetFertilizer
    };

    public bool IsWithinAcceptableRange() =>
        Math.Abs(CurrentTemperature - TargetTemperature) <= TempTolerance &&
        Math.Abs(CurrentHumidity - TargetHumidity) <= HumidityTolerance &&
        Math.Abs(CurrentLight - TargetLight) <= LightTolerance &&
        Math.Abs(CurrentFertilizer - TargetFertilizer) <= FertilizerTolerance;
}
