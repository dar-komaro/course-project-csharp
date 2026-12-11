using System;

namespace Greenhouse
{
    public class Greenhouse
    {
        private readonly BaseSensor[] _sensors;
        private double _temperature;
        public string Title {  get; init; }
        private readonly int _criticalBatteryThreshold = 96;

        // Свойство-делегат для динамической смены реакции на низкий заряд (аналог std::function в поле)
        public Action<BaseSensor> AlertHandler { get; set; } = sensor =>
        {
            Console.WriteLine($"[Штатное уведомление] Датчик \"{sensor.Name}\" требует внимания (заряд {sensor.Battery}%).");
        };

        // Метод с захватом 'this' в лямбде
        public void CheckSensorsWithThisCapture()
        {
            foreach (var sensor in _sensors.Where(s => s.Battery < _criticalBatteryThreshold))
            {
                AlertHandler(sensor);
            }
        }

        public Greenhouse(string title, double startTemperature, Tariff tariff)
        {
            Title = title;
            Temperature = startTemperature;
            _sensors = new BaseSensor[]
            {
                new TemperatureSensor("Датчик Температуры T1", tariff, 24.0),
                new HumiditySensor("Датчик Влажности H1", tariff, 65.0),
                new LightSensor("Датчик Освещенности L1", tariff, 5000.0),
                new FertilizerSensor("Датчик Удобрений F1", tariff, 60.0)
            };

            Console.WriteLine($"[+Greenhouse] Теплица \"{Title}\" создана.");
        }

        public double Temperature
        {
            get => _temperature;
            private set
            {
                if (value < -20.0 || value > 50.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "Некорректная температура для теплицы!");
                }
                _temperature = value;
            }
        }

        public void FullInspection()
        {
            Console.WriteLine($"\n--- Запуск опроса 4-х датчиков теплицы \"{Title}\" ---");

            foreach (var sensor in _sensors)
            {
                sensor.TakeMeasurement();
            }
        }

        public override string ToString() => $"Теплица: {Title} | Температура: {Temperature}°C";

        public void PrintStatus()
        {
            Console.WriteLine($"Теплица: {Title}");
            Console.WriteLine("Состояние установленных приборов:");
            foreach (var sensor in _sensors)
            {
                Console.WriteLine($"  -> {sensor.PrintInfo()}");
            }
        }

        public BaseSensor this[int index]
        {
            get
            {
                if (index < 0 || index >= _sensors.Length)
                    throw new IndexOutOfRangeException(
                        $"Датчик с индексом {index} не существует. В теплице {_sensors.Length} датчика.");
                return _sensors[index];
            }
        }

        // Перегрузка 1: поиск по названию
        public BaseSensor? FindSensor(string name)
        {
            foreach (var sensor in _sensors)
            {
                if (sensor.Name == name)
                    return sensor;
            }
            return null;
        }

        // Перегрузка 2: поиск по инвентарному номеру
        public BaseSensor? FindSensor(int inventoryNumber)
        {
            foreach (var sensor in _sensors)
            {
                if (sensor.InventoryNumber == inventoryNumber)
                    return sensor;
            }
            return null;
        }

    }
}
