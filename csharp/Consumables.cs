#nullable enable

namespace GreenhouseSystem;

public sealed class Consumables
{
    public double WaterLevel { get; private set; }
    public double TankCapacity { get; }
    public double FertilizerLevel { get; private set; }
    public double TotalExpenses { get; private set; }

    public Consumables(double initialWater, double tankCapacity, double initialFertilizer)
    {
        if (tankCapacity <= 0.0)
        {
            throw new GreenhouseException("Вместимость бака должна быть больше нуля.");
        }

        if (initialWater < 0.0 || initialWater > tankCapacity)
        {
            throw new GreenhouseException("Начальный объём воды выходит за пределы вместимости бака.");
        }

        if (initialFertilizer < 0.0)
        {
            throw new GreenhouseException("Начальный запас удобрений не может быть отрицательным.");
        }

        WaterLevel = initialWater;
        TankCapacity = tankCapacity;
        FertilizerLevel = initialFertilizer;
        TotalExpenses = 0.0;
    }

    public void ConsumeWater(double amount)
    {
        if (amount < 0.0)
        {
            throw new GreenhouseException("Расход воды не может быть отрицательным.");
        }

        if (WaterLevel <= 0.0 || WaterLevel < amount)
        {
            throw new EmptyTankException("Недостаточно воды в баке для выполнения операции.");
        }

        WaterLevel -= amount;
    }

    public void ConsumeFertilizer(double amount)
    {
        if (amount < 0.0)
        {
            throw new GreenhouseException("Расход удобрений не может быть отрицательным.");
        }

        if (FertilizerLevel <= 0.0 || FertilizerLevel < amount)
        {
            throw new EmptyTankException("Недостаточно удобрений в дозаторе.");
        }

        FertilizerLevel -= amount;
    }

    public void AddExpense(double amount)
    {
        if (amount < 0.0)
        {
            throw new GreenhouseException("Сумма затрат не может быть отрицательной.");
        }

        TotalExpenses += amount;
    }

    public void Replenish(double water, double fertilizer)
    {
        if (water < 0.0 || fertilizer < 0.0)
        {
            throw new GreenhouseException("Объёмы пополнения не могут быть отрицательными.");
        }

        WaterLevel = Math.Min(TankCapacity, WaterLevel + water);
        FertilizerLevel += fertilizer;
    }

    public void RestoreState(double waterLevel, double fertilizerLevel, double totalExpenses)
    {
        if (waterLevel < 0.0 || waterLevel > TankCapacity ||
            fertilizerLevel < 0.0 || totalExpenses < 0.0)
        {
            throw new GreenhouseException("Повреждённые данные ресурсов в файле сохранения.");
        }

        WaterLevel = waterLevel;
        FertilizerLevel = fertilizerLevel;
        TotalExpenses = totalExpenses;
    }
}
