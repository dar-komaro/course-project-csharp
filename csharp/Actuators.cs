#nullable enable

namespace GreenhouseSystem;

public abstract class BaseActuator
{
    private const int InitialActuatorCode = 1;

    private static int _nextCode = InitialActuatorCode;

    public int Code { get; }
    public string Name { get; }
    public bool IsOperational { get; set; }

    protected BaseActuator(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new GreenhouseException("Название исполнительной системы не может быть пустым.");
        }

        Code = _nextCode++;
        Name = name;
        IsOperational = true;
    }

    public abstract double ExecuteCorrection(
        double intensity,
        Microclimate climate,
        Consumables consumables,
        Tariff tariff);

    public void Repair() => IsOperational = true;

    protected void EnsureReady()
    {
        if (!IsOperational)
        {
            throw new GreenhouseException($"Исполнительная система «{Name}» неисправна и требует обслуживания.");
        }
    }
}

public sealed class WateringSystem : BaseActuator
{
    private const double MaxHumidityPercent = 100.0;
    private const double WaterLitersPerUnit = 5.0;
    private const double PumpEnergyPerUnit = 0.2;
    private const double HumidityGainPerUnit = 4.0;

    public WateringSystem()
        : base("Система полива")
    {
    }

    public override double ExecuteCorrection(
        double intensity,
        Microclimate climate,
        Consumables consumables,
        Tariff tariff)
    {
        EnsureReady();
        if (intensity <= 0.0)
        {
            throw new GreenhouseException("Интенсивность полива должна быть больше нуля.");
        }

        double waterNeeded = intensity * WaterLitersPerUnit;
        double energyNeeded = intensity * PumpEnergyPerUnit;

        consumables.ConsumeWater(waterNeeded);

        double cost = tariff.CalculateWorkCost(waterNeeded, energyNeeded, 0.0);
        consumables.AddExpense(cost);

        double newHumidity = Math.Min(
            MaxHumidityPercent,
            climate.CurrentHumidity + (intensity * HumidityGainPerUnit));
        climate.UpdateReading("humidity", newHumidity);

        return cost;
    }
}

public sealed class HeatingSystem : BaseActuator
{
    private const double HeatingEnergyPerUnit = 1.5;
    private const double TempGainPerUnit = 1.5;

    public HeatingSystem()
        : base("Система обогрева")
    {
    }

    public override double ExecuteCorrection(
        double intensity,
        Microclimate climate,
        Consumables consumables,
        Tariff tariff)
    {
        EnsureReady();
        if (intensity <= 0.0)
        {
            throw new GreenhouseException("Интенсивность обогрева должна быть больше нуля.");
        }

        double energyNeeded = intensity * HeatingEnergyPerUnit;
        double cost = tariff.CalculateWorkCost(0.0, energyNeeded, 0.0);
        consumables.AddExpense(cost);

        double newTemp = climate.CurrentTemperature + (intensity * TempGainPerUnit);
        climate.UpdateReading("temperature", newTemp);

        return cost;
    }
}

public sealed class CoolingSystem : BaseActuator
{
    private const double CoolingEnergyPerUnit = 1.1;
    private const double TempDropPerUnit = 1.5;

    public CoolingSystem()
        : base("Система охлаждения")
    {
    }

    public override double ExecuteCorrection(
        double intensity,
        Microclimate climate,
        Consumables consumables,
        Tariff tariff)
    {
        EnsureReady();
        if (intensity <= 0.0)
        {
            throw new GreenhouseException("Интенсивность охлаждения должна быть больше нуля.");
        }

        double energyNeeded = intensity * CoolingEnergyPerUnit;
        double cost = tariff.CalculateWorkCost(0.0, energyNeeded, 0.0);
        consumables.AddExpense(cost);

        double newTemp = climate.CurrentTemperature - (intensity * TempDropPerUnit);
        climate.UpdateReading("temperature", newTemp);

        return cost;
    }
}

public sealed class LightingSystem : BaseActuator
{
    private const double LightingEnergyPerUnit = 0.8;
    private const double LightGainPerUnit = 150.0;

    public LightingSystem()
        : base("Система освещения")
    {
    }

    public override double ExecuteCorrection(
        double intensity,
        Microclimate climate,
        Consumables consumables,
        Tariff tariff)
    {
        EnsureReady();
        if (intensity <= 0.0)
        {
            throw new GreenhouseException("Интенсивность освещения должна быть больше нуля.");
        }

        double energyNeeded = intensity * LightingEnergyPerUnit;
        double cost = tariff.CalculateWorkCost(0.0, energyNeeded, 0.0);
        consumables.AddExpense(cost);

        double newLight = climate.CurrentLight + (intensity * LightGainPerUnit);
        climate.UpdateReading("light", newLight);

        return cost;
    }
}

public sealed class FertilizerSystem : BaseActuator
{
    private const double FertilizerKgPerUnit = 0.25;
    private const double DispenserEnergyPerUnit = 0.15;
    private const double FertilizerGainPerUnit = 1.0;

    public FertilizerSystem()
        : base("Система внесения удобрений")
    {
    }

    public override double ExecuteCorrection(
        double intensity,
        Microclimate climate,
        Consumables consumables,
        Tariff tariff)
    {
        EnsureReady();
        if (intensity <= 0.0)
        {
            throw new GreenhouseException("Интенсивность подачи удобрений должна быть больше нуля.");
        }

        double fertilizerNeeded = intensity * FertilizerKgPerUnit;
        double energyNeeded = intensity * DispenserEnergyPerUnit;

        consumables.ConsumeFertilizer(fertilizerNeeded);

        double cost = tariff.CalculateWorkCost(0.0, energyNeeded, fertilizerNeeded);
        consumables.AddExpense(cost);

        double newFertilizer = climate.CurrentFertilizer + (intensity * FertilizerGainPerUnit);
        climate.UpdateReading("fertilizer", newFertilizer);

        return cost;
    }
}
