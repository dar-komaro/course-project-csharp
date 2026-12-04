using System;

namespace Greenhouse
{
    public readonly struct Rubles : IEquatable<Rubles>, IComparable<Rubles>
    {
        public long Kopecks { get; }

        public Rubles(long rubles, int kopecks = 0)
        {
            Kopecks = rubles * 100 + kopecks;
        }

        private Rubles(long totalKopecks)
        {
            Kopecks = totalKopecks;
        }

        // Арифметические операторы
        public static Rubles operator +(Rubles left, Rubles right) =>
            new(left.Kopecks + right.Kopecks);

        public static Rubles operator *(Rubles price, int count) =>
            new(price.Kopecks * count);

        public static Rubles operator *(int count, Rubles price) =>
            price * count;

        // Операторы сравнения
        public static bool operator ==(Rubles left, Rubles right) =>
            left.Kopecks == right.Kopecks;

        public static bool operator !=(Rubles left, Rubles right) =>
            !(left == right);

        public static bool operator <(Rubles left, Rubles right) =>
            left.Kopecks < right.Kopecks;

        public static bool operator >(Rubles left, Rubles right) =>
            left.Kopecks > right.Kopecks;

        // Обязательное переопределение Equals, GetHashCode, CompareTo и ToString
        public bool Equals(Rubles other) => this == other;

        public override bool Equals(object? obj) =>
            obj is Rubles other && Equals(other);

        public override int GetHashCode() => Kopecks.GetHashCode();

        public int CompareTo(Rubles other) => Kopecks.CompareTo(other.Kopecks);

        public override string ToString()
        {
            long rub = Kopecks / 100;
            long kop = Math.Abs(Kopecks % 100);
            return $"{rub},{kop:D2} руб.";
        }
    }
}
