using System;
using System.Numerics;

namespace Greenhouse
{
    public static class Analytics
    {
        public static double CalculatePercent<T>(T part, T whole) where T : INumber<T>
        {
            if (whole == T.Zero)
            {
                throw new ArgumentException("Общее значение не может быть равно нулю", nameof(whole));
            }
            return 100.0 * double.CreateChecked(part) / double.CreateChecked(whole);
        }

        public static Rubles CalculateTotalCost(ReadOnlySpan<Rubles> amounts)
        {
            var total = new Rubles(0);
            foreach (var amount in amounts)
            {
                total += amount;
            }
            return total;
        }
    }
}
