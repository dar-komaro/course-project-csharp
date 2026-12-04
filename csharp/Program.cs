using System;

namespace Greenhouse
{
    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var tariff = new Tariff("Тариф1", 1.25);

            Console.WriteLine("\n Перегрузка методов (FindSensor)");
            var gh = new Greenhouse("Теплица №1",22.0, tariff);

            if (gh.FindSensor("Датчик Освещенности L1") is { } byName)
                Console.WriteLine($"Найдено по имени: {byName.PrintInfo()}");

            if (gh.FindSensor(2) is { } byId)
                Console.WriteLine($"Найдено по инв. номеру: {byId.PrintInfo()}");

            Console.WriteLine("\nПерегрузка операторов (Rubles) и аналог friend (internal)");
            var baseTariff = new Rubles(15, 50); // 15,50 руб.
            var serviceFee = new Rubles(100);    // 100,00 руб.

            Rubles total = baseTariff * 4 + serviceFee + new Rubles(0, 50);
            Console.WriteLine($"Итоговая стоимость: {total}");
            Console.WriteLine($"Тариф < платы за сервис: {baseTariff < serviceFee}");
            Console.WriteLine($"Итого == 162,50 руб.:    {total == new Rubles(162, 50)}");
            Console.WriteLine(tariff.GetInternalAuditInfo()); // вызов internal-метода

            Console.WriteLine("\nОбобщённый метод с ограничением INumber<T>");
            Console.WriteLine($"Активно датчиков: {Analytics.CalculatePercent(3, 4)}%");
            Console.WriteLine($"Уровень освещённости: {Analytics.CalculatePercent(4500.0, 6000.0)}%");

            Console.WriteLine("\nОбобщённый класс SensorSection<T>");
            var tempSection = new SensorSection<TemperatureSensor>("Климат-зона А");
            tempSection.Add(new TemperatureSensor("Т1", tariff, 23.0));
            tempSection.Add(new TemperatureSensor("Т2", tariff, 25.5));

            Console.WriteLine($"Целевая температура первого датчика: {tempSection[0].TargetTemp} °C");
            tempSection.InspectAll();

            var mainSection = new SensorSection<BaseSensor>("Главный зал");
            mainSection.Add(new LightSensor("Свет-Главный", tariff, 5500.0));

            mainSection.TakeAll(tempSection);
            Console.WriteLine($"После переноса: в главном зале = {mainSection.Count}, в термо-секции = {tempSection.Count}");
            mainSection.InspectAll();
        }
    }
}
