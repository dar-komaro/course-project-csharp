using System;
using System.Collections.Generic;
using System.Linq;

namespace Greenhouse
{
    class Program
    {
        // Замена обобщённой лямбды C++ (в C# обобщённых лямбд нет -> используем обобщённый метод)
        static void PrintContainer<T>(string label, IEnumerable<T> container)
        {
            Console.Write($"{label}: ");
            foreach (var item in container)
            {
                Console.Write($"[{item}] ");
            }
            Console.WriteLine();
        }

        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var tariff = new Tariff("Тариф1", 1.25);

            Console.WriteLine("\n--- 1. Коллекции .NET и LINQ (аналог STL и std::views) ---");
            {
                // 1. Массив T[] (аналог std::array)
                Rubles[] zoneTariffs =
                {
                    new(10, 0),
                    new(15, 50),
                    new(20, 0)
                };

                // 2. List<BaseSensor> (аналог std::vector<unique_ptr<BaseSensor>>)
                var sensorPool = new List<BaseSensor>
                {
                    new TemperatureSensor("Термо-Юг", tariff, 24.0),
                    new HumiditySensor("Влага-Центр", tariff, 65.0),
                    new LightSensor("Свет-Восток", tariff, 5500.0),
                    new FertilizerSensor("Удобрения-Запад", tariff, 60.0),
                    new TemperatureSensor("Термо-Резерв", tariff, 22.0)
                };

                sensorPool[0].TakeMeasurement(); // 95%
                sensorPool[2].TakeMeasurement();
                sensorPool[2].TakeMeasurement();
                sensorPool[2].TakeMeasurement(); // 85%
                sensorPool[4].Strategy = new EcoMode();
                sensorPool[4].TakeMeasurement(); // 99%

                // MinBy и MaxBy (аналог min_element / max_element)
                var minSensor = sensorPool.MinBy(s => s.Battery)!;
                var maxSensor = sensorPool.MaxBy(s => s.Battery)!;
                Console.WriteLine($"\nМин. заряд:  {minSensor.Name} ({minSensor.Battery}%)");
                Console.WriteLine($"Макс. заряд: {maxSensor.Name} ({maxSensor.Battery}%)");

                // FirstOrDefault (аналог find_if)
                var foundSensor = sensorPool.FirstOrDefault(s => s.Name.StartsWith("Свет"));
                if (foundSensor != null)
                {
                    Console.WriteLine($"Найдено через FirstOrDefault: {foundSensor.PrintInfo()}");
                }

                // Any (аналог any_of)
                bool hasLowBattery = sensorPool.Any(s => s.Battery < 90);
                Console.WriteLine($"Есть датчики с зарядом < 90%: {hasLowBattery}");

                // List.Sort (аналог std::sort)
                sensorPool.Sort((a, b) => a.Battery.CompareTo(b.Battery));
                Console.WriteLine("\nФонд датчиков после Sort (по заряду):");
                foreach (var s in sensorPool)
                {
                    Console.WriteLine($"  * {s.Name} — {s.Battery}%");
                }

                // Where + ToList (аналог copy_if)
                var needAttention = sensorPool.Where(s => s.Battery < 98).ToList();
                Console.WriteLine($"Отфильтровано датчиков с зарядом < 98% (Where + ToList): {needAttention.Count} шт.");

                // Select + ToArray (аналог std::transform)
                var rechargeCosts = sensorPool
                    .Select(s => new Rubles(2, 0) * (100 - s.Battery))
                    .ToArray();

                // ReadOnlySpan<Rubles> (аналог std::span)
                Console.WriteLine($"Сумма базовых тарифов зон (массив + Span): {Analytics.CalculateTotalCost(zoneTariffs)}");
                Console.WriteLine($"Общая стоимость дозарядки (массив + Span):  {Analytics.CalculateTotalCost(rechargeCosts)}");

                // Ленивый запрос LINQ Where + Select (аналог std::views::filter | std::views::transform)
                var freshSensorNames = sensorPool
                    .Where(s => s.Battery >= 95)
                    .Select(s => s.Name);

                Console.Write("Датчики с зарядом >= 95% (ленивый LINQ): ");
                foreach (var name in freshSensorNames)
                {
                    Console.Write($"[{name}] ");
                }
                Console.WriteLine();

                // RemoveAll (аналог remove_if + erase)
                sensorPool.RemoveAll(s => s.Name == "Термо-Резерв");
                Console.WriteLine($"Размер фонда после RemoveAll: {sensorPool.Count} шт.");

                // 3. LinkedList<string> (аналог std::list)
                var calibrationQueue = new LinkedList<string>(new[] { "Термо-Юг", "Свет-Восток", "Удобрения-Запад" });
                calibrationQueue.AddLast("Влага-Центр");
                calibrationQueue.Remove("Свет-Восток");
                Console.WriteLine($"Осталось в очереди калибровки (LinkedList): {calibrationQueue.Count} шт.");

                // 4. SortedDictionary<string, Rubles> (аналог std::map — сортировка по ключу)
                var zoneExpenses = new SortedDictionary<string, Rubles>
                {
                    ["Зона Юг"] = new Rubles(120, 0),
                    ["Зона Восток"] = new Rubles(85, 50)
                };
                zoneExpenses["Зона Запад"] = new Rubles(45, 0);

                Console.WriteLine("Справочник расходов по зонам (SortedDictionary):");
                foreach (var (zone, sum) in zoneExpenses)
                {
                    Console.WriteLine($"  * {zone}: {sum}");
                }
            }

            Console.WriteLine("\n--- 2. Иерархия record + switch (аналог std::variant + std::visit) ---");
            {
                var actions = new List<GreenhouseAction>
                {
                    new WateringCmd("Зона рассады", 12.5),
                    new LightingCmd(80),
                    new AlertNotice("Повышенная влажность в секторе Б")
                };

                foreach (var action in actions)
                {
                    string description = action switch
                    {
                        WateringCmd w => $"[Полив] Зона: {w.Zone}, объём: {w.Liters} л.",
                        LightingCmd l => $"[Освещение] Мощность ламп установлена на {l.PowerPercent}%.",
                        AlertNotice a => $"[Тревога] {a.Message}",
                        _ => throw new ArgumentOutOfRangeException(nameof(action))
                    };
                    Console.WriteLine(description);
                }
            }

            Console.WriteLine("\n--- 3. Захват переменной в лямбде и Action<BaseSensor> в свойстве ---");
            {
                var batteryLevels = new List<int> { 95, 80, 60, 45 };
                int threshold = 90;

                // В C# лямбда захватывает саму переменную (видит её последующее изменение)
                Func<int, bool> isBelowThreshold = b => b < threshold;

                threshold = 70; // Меняем переменную ПОСЛЕ создания лямбды
                Console.WriteLine($"Лямбда в C# видит новое значение threshold (70): {batteryLevels.Count(isBelowThreshold)} шт.");

                var gh = new Greenhouse("Теплица-Автомат", 22.0, tariff);
                gh.FullInspection();

                Console.WriteLine("Проверка с поведением по умолчанию:");
                gh.CheckSensorsWithThisCapture();

                // Меняем реакцию в свойстве AlertHandler (аналог std::function)
                gh.AlertHandler = s =>
                {
                    Console.WriteLine($"[АВАРИЙНЫЙ ПРОТОКОЛ] Срочно зарядить \"{s.Name}\"! Текущий заряд: {s.Battery}%");
                };

                Console.WriteLine("Проверка после смены лямбды в AlertHandler:");
                gh.CheckSensorsWithThisCapture();
            }

            Console.WriteLine("\n--- 4. Обобщённый метод PrintContainer<T> (замена обобщённой лямбды) ---");
            {
                var list = new List<int> { 10, 20, 30 };
                var linked = new LinkedList<string>(new[] { "Темп", "Свет", "Влага" });

                PrintContainer("Вывод List<int>", list);
                PrintContainer("Вывод LinkedList<string>", linked);
            }
        }
    }
}
