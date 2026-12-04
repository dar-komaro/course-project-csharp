using System;
using System.Collections.Generic;

namespace Greenhouse
{
    public class SensorSection<T> where T : BaseSensor
    {
        private readonly string _title;
        private readonly List<T> _items = new();

        public SensorSection(string title)
        {
            _title = title;
        }

        // Обычные методы
        public void Add(T sensor)
        {
            ArgumentNullException.ThrowIfNull(sensor);
            _items.Add(sensor);
        }

        public int Count => _items.Count;

        // Индексатор (аналог operator[] в C++)
        public T this[int index] => _items[index];

        public void InspectAll()
        {
            Console.WriteLine($"[Секция \"{_title}\"] Проверка датчиков ({_items.Count} шт.):");
            foreach (var item in _items)
            {
                item.TakeMeasurement();
            }
        }

        public List<T> ReleaseAll()
        {
            var released = new List<T>(_items);
            _items.Clear();
            return released;
        }

        // Обобщённый метод со своим параметром U, помимо параметра класса T
        public void TakeAll<U>(SensorSection<U> other) where U : T
        {
            foreach (var item in other.ReleaseAll())
            {
                _items.Add(item);
            }
        }
    }
}
