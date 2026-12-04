using System;
using System.Numerics;

namespace Greenhouse
{
    public static class Analytics
    {
        // Обобщённый метод с ограничением на числовые типы
        public static double CalculatePercent<T>(T part, T whole) where T : INumber<T>
        {
            if (whole == T.Zero)
            {
                throw new ArgumentException("Общее значение не может быть равно нулю", nameof(whole));
            }
            return 100.0 * double.CreateChecked(part) / double.CreateChecked(whole);
        }
    }
}
