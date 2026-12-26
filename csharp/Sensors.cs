#nullable enable

namespace GreenhouseSystem;

public interface IMeasurementStrategy
{
    double BatteryDrain { get; }
    string ModeName { get; }
    double ApplyPrecisionFilter(double rawValue);
}

public sealed class StandardMode : IMeasurementStrategy
{
    private const double StandardBatteryDrain = 8.0;

    public double BatteryDrain => StandardBatteryDrain;
    public string ModeName => "Обычный";
    public double ApplyPrecisionFilter(double rawValue) => rawValue;
}

public sealed class EcoMode : IMeasurementStrategy
{
    private const double EcoBatteryDrain = 3.0;
    private const double EcoRoundingFactor = 10.0;

    public double BatteryDrain => EcoBatteryDrain;
    public string ModeName => "Экономный";
    public double ApplyPrecisionFilter(double rawValue) =>
        Math.Round(rawValue * EcoRoundingFactor) / EcoRoundingFactor;
}

public abstract class BaseSensor
{
    private const int InitialSensorId = 100;
    private const double MaxBatteryLevel = 100.0;

    private static int _nextInventoryId = InitialSensorId;
    private IMeasurementStrategy _strategy;

    public int InventoryId { get; }
    public string Name { get; }
    public double BatteryLevel { get; private set; }
    public string CurrentModeName => _strategy.ModeName;

    protected BaseSensor(string name, IMeasurementStrategy? strategy)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new GreenhouseException("Название датчика не может быть пустым.");
        }

        _strategy = strategy ?? throw new GreenhouseException("Стратегия измерения датчика не может быть пустой.");
        InventoryId = _nextInventoryId++;
        Name = name;
        BatteryLevel = MaxBatteryLevel;
    }

    public double TakeMeasurement(Microclimate climate)
    {
        if (BatteryLevel <= 0.0)
        {
            throw new LowBatteryException($"Датчик «{Name}» полностью разряжен (0%).");
        }

        double rawValue = ReadRawValue(climate);
        double measuredValue = _strategy.ApplyPrecisionFilter(rawValue);

        BatteryLevel = Math.Max(0.0, BatteryLevel - _strategy.BatteryDrain);
        UpdateClimateParameter(climate, measuredValue);

        return measuredValue;
    }

    public void ReplaceBattery() => BatteryLevel = MaxBatteryLevel;

    public void SetBatteryLevel(double level)
    {
        if (level < 0.0 || level > MaxBatteryLevel)
        {
            throw new GreenhouseException("Некорректный уровень заряда батареи в файле сохранения.");
        }

        BatteryLevel = level;
    }

    public void SetStrategy(IMeasurementStrategy strategy)
    {
        _strategy = strategy ?? throw new GreenhouseException("Невозможно установить пустую стратегию измерения.");
    }

    protected abstract double ReadRawValue(Microclimate climate);
    protected abstract void UpdateClimateParameter(Microclimate climate, double measuredValue);
}

public sealed class TemperatureSensor : BaseSensor
{
    public TemperatureSensor(IMeasurementStrategy? strategy = null)
        : base("Датчик температуры", strategy ?? new StandardMode())
    {
    }

    protected override double ReadRawValue(Microclimate climate) => climate.CurrentTemperature;
    protected override void UpdateClimateParameter(Microclimate climate, double measuredValue) =>
        climate.UpdateReading("temperature", measuredValue);
}

public sealed class HumiditySensor : BaseSensor
{
    public HumiditySensor(IMeasurementStrategy? strategy = null)
        : base("Датчик влажности", strategy ?? new StandardMode())
    {
    }

    protected override double ReadRawValue(Microclimate climate) => climate.CurrentHumidity;
    protected override void UpdateClimateParameter(Microclimate climate, double measuredValue) =>
        climate.UpdateReading("humidity", measuredValue);
}

public sealed class LightSensor : BaseSensor
{
    public LightSensor(IMeasurementStrategy? strategy = null)
        : base("Датчик освещённости", strategy ?? new StandardMode())
    {
    }

    protected override double ReadRawValue(Microclimate climate) => climate.CurrentLight;
    protected override void UpdateClimateParameter(Microclimate climate, double measuredValue) =>
        climate.UpdateReading("light", measuredValue);
}

public sealed class FertilizerSensor : BaseSensor
{
    public FertilizerSensor(IMeasurementStrategy? strategy = null)
        : base("Датчик удобрений", strategy ?? new StandardMode())
    {
    }

    protected override double ReadRawValue(Microclimate climate) => climate.CurrentFertilizer;
    protected override void UpdateClimateParameter(Microclimate climate, double measuredValue) =>
        climate.UpdateReading("fertilizer", measuredValue);
}
