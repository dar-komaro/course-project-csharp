#nullable enable

namespace GreenhouseSystem;

public sealed class Tariff
{
    public double SensorPollPrice { get; }
    public double WaterPricePerLiter { get; }
    public double ElectricityPricePerKwh { get; }
    public double FertilizerPricePerKg { get; }

    public Tariff(
        double sensorPollPrice,
        double waterPricePerLiter,
        double electricityPricePerKwh,
        double fertilizerPricePerKg)
    {
        if (sensorPollPrice < 0.0 || waterPricePerLiter < 0.0 ||
            electricityPricePerKwh < 0.0 || fertilizerPricePerKg < 0.0)
        {
            throw new GreenhouseException("Ставки тарифа не могут быть отрицательными.");
        }

        SensorPollPrice = sensorPollPrice;
        WaterPricePerLiter = waterPricePerLiter;
        ElectricityPricePerKwh = electricityPricePerKwh;
        FertilizerPricePerKg = fertilizerPricePerKg;
    }

    public double CalculatePollCost() => SensorPollPrice;

    public double CalculateWorkCost(double waterLiters, double energyKwh, double fertilizerKg) =>
        (waterLiters * WaterPricePerLiter) +
        (energyKwh * ElectricityPricePerKwh) +
        (fertilizerKg * FertilizerPricePerKg);
}
