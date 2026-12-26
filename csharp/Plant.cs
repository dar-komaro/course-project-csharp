#nullable enable

namespace GreenhouseSystem;

public enum GrowthPhase
{
    Seedling,     // Рассада
    ActiveGrowth, // Активный рост
    Flowering,    // Цветение
    Fruiting,     // Плодоношение
    Overripe,     // Перезревшее
    Withered      // Увядшее
}

public static class GrowthPhaseExtensions
{
    public static string ToDisplayString(this GrowthPhase phase) => phase switch
    {
        GrowthPhase.Seedling => "Рассада",
        GrowthPhase.ActiveGrowth => "Активный рост",
        GrowthPhase.Flowering => "Цветение",
        GrowthPhase.Fruiting => "Плодоношение",
        GrowthPhase.Overripe => "Перезревшее",
        GrowthPhase.Withered => "Увядшее",
        _ => "Неизвестно"
    };
}

public sealed record Harvest
{
    private const int TopGradeMinHealth = 80;
    private const int FirstGradeMinHealth = 50;

    public string HarvestDate { get; }
    public double WeightKg { get; }
    public double TotalCost { get; }
    public string Grade { get; }

    public Harvest(
        string harvestDate,
        double weightKg,
        double totalCost,
        string grade = "Высший сорт")
    {
        if (string.IsNullOrWhiteSpace(harvestDate))
        {
            throw new GreenhouseException("Дата сбора урожая не может быть пустой.");
        }

        if (weightKg <= 0.0 || totalCost < 0.0)
        {
            throw new GreenhouseException("Масса урожая должна быть больше нуля, а себестоимость — неотрицательной.");
        }

        if (string.IsNullOrWhiteSpace(grade))
        {
            throw new GreenhouseException("Сортность урожая не может быть пустой.");
        }

        HarvestDate = harvestDate;
        WeightKg = weightKg;
        TotalCost = totalCost;
        Grade = grade;
    }

    public static string DetermineGradeByHealth(int healthIndex) => healthIndex switch
    {
        >= TopGradeMinHealth => "Высший сорт",
        >= FirstGradeMinHealth => "Первый сорт",
        _ => "Второй сорт"
    };

    public double CalculateProfit(double marketPricePerKg) =>
        (WeightKg * marketPricePerKg) - TotalCost;
}

public sealed class Plant
{
    public const int PollsPerDay = 2;

    private const int InitialPlantId = 1;
    private const int MaxHealthIndex = 100;
    private const int MinHealthIndex = 0;
    private const int HealthRecoveryStep = 5;
    private const int HealthDamageStep = 15;
    private const int PreHarvestPhaseCount = 3;
    private const int MinCyclesPerPhase = 1;
    private const int MinGrowthDays = 2;

    private static int _nextId = InitialPlantId;

    public int Id { get; }
    public string CropName { get; }
    public int GrowthDaysToHarvest { get; }
    public int CyclesPerPhase { get; }
    public int HealthIndex { get; private set; }
    public GrowthPhase Phase { get; private set; }
    public int CyclesInCurrentPhase { get; private set; }
    public double AccumulatedCost { get; private set; }

    public bool IsReadyForHarvest => Phase == GrowthPhase.Fruiting;
    public bool IsAlive => HealthIndex > 0 && Phase != GrowthPhase.Withered;
    public bool CanBeRemoved =>
        Phase == GrowthPhase.Overripe || Phase == GrowthPhase.Withered || HealthIndex <= 0;

    public Plant(string cropName, int growthDaysToHarvest)
    {
        if (string.IsNullOrWhiteSpace(cropName))
        {
            throw new GreenhouseException("Название культуры не может быть пустым.");
        }

        if (growthDaysToHarvest < MinGrowthDays)
        {
            throw new GreenhouseException("Срок созревания культуры должен быть не меньше 2 дней.");
        }

        Id = _nextId++;
        CropName = cropName;
        GrowthDaysToHarvest = growthDaysToHarvest;
        CyclesPerPhase = Math.Max(MinCyclesPerPhase, (growthDaysToHarvest * PollsPerDay) / PreHarvestPhaseCount);
        HealthIndex = MaxHealthIndex;
        Phase = GrowthPhase.Seedling;
        CyclesInCurrentPhase = 0;
        AccumulatedCost = 0.0;
    }

    public void UpdateHealth(Microclimate climate)
    {
        if (!IsAlive)
        {
            return;
        }

        if (climate.IsWithinAcceptableRange())
        {
            HealthIndex = Math.Min(MaxHealthIndex, HealthIndex + HealthRecoveryStep);
        }
        else
        {
            HealthIndex = Math.Max(MinHealthIndex, HealthIndex - HealthDamageStep);
            if (HealthIndex == MinHealthIndex)
            {
                Phase = GrowthPhase.Withered;
            }
        }
    }

    public void AdvanceGrowthPhase()
    {
        if (!IsAlive)
        {
            return;
        }

        CyclesInCurrentPhase++;

        if (CyclesInCurrentPhase < CyclesPerPhase)
        {
            return;
        }

        CyclesInCurrentPhase = 0;

        switch (Phase)
        {
            case GrowthPhase.Seedling:
                Phase = GrowthPhase.ActiveGrowth;
                break;
            case GrowthPhase.ActiveGrowth:
                Phase = GrowthPhase.Flowering;
                break;
            case GrowthPhase.Flowering:
                Phase = GrowthPhase.Fruiting;
                break;
            case GrowthPhase.Fruiting:
                Phase = GrowthPhase.Overripe;
                break;
            case GrowthPhase.Overripe:
                Phase = GrowthPhase.Withered;
                HealthIndex = MinHealthIndex;
                break;
            case GrowthPhase.Withered:
                break;
        }
    }

    public void AddAccumulatedCost(double cost)
    {
        if (cost < 0.0)
        {
            throw new GreenhouseException("Затраты на растение не могут быть отрицательными.");
        }

        AccumulatedCost += cost;
    }

    public void RestoreState(int healthIndex, GrowthPhase phase, int cyclesInPhase, double accumulatedCost)
    {
        if (healthIndex < MinHealthIndex || healthIndex > MaxHealthIndex ||
            cyclesInPhase < 0 || accumulatedCost < 0.0)
        {
            throw new GreenhouseException("Повреждённые данные растения в файле сохранения.");
        }

        HealthIndex = healthIndex;
        Phase = phase;
        CyclesInCurrentPhase = cyclesInPhase;
        AccumulatedCost = accumulatedCost;
    }
}
