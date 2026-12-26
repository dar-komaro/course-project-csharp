#nullable enable

using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace GreenhouseSystem;

internal static class Program
{
    private const double PollPrice = 2.5;
    private const double WaterPrice = 0.4;
    private const double ElectricityPrice = 5.2;
    private const double FertilizerPrice = 45.0;

    private const int MenuExit = 0;
    private const int MenuStatus = 1;
    private const int MenuRunCycle = 2;
    private const int MenuPlantCrop = 3;
    private const int MenuSetTargetClimate = 4;
    private const int MenuCollectHarvest = 5;
    private const int MenuRemovePlant = 6;
    private const int MenuService = 7;
    private const int MenuToggleSensorMode = 8;
    private const int MenuManualActuator = 9;
    private const int MenuViewLog = 10;
    private const int MenuResetState = 11;

    private const int ActuatorWateringCode = 1;
    private const int ActuatorHeatingCode = 2;
    private const int ActuatorCoolingCode = 3;
    private const int ActuatorLightingCode = 4;
    private const int ActuatorFertilizerCode = 5;

    private const int SensorModeSingle = 1;
    private const int SensorModeAllEco = 2;
    private const int SensorModeAllStandard = 3;

    private const int LogFilterAll = 1;
    private const int LogFilterCritical = 2;

    private const int DateLength = 10;
    private const int FirstDotPos = 2;
    private const int SecondDotPos = 5;
    private const int MinYear = 2000;
    private const int MaxYear = 2100;

    private static int Main()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            var tariff = new Tariff(PollPrice, WaterPrice, ElectricityPrice, FertilizerPrice);
            var gh = new Greenhouse("Алтай-Агро №1", tariff);

            if (gh.LoadState())
            {
                Console.WriteLine("[Система]: Предыдущее состояние теплицы успешно загружено!");
            }
            else
            {
                Console.WriteLine("[Система]: Создана новая теплица.");
            }

            while (true)
            {
                PrintMenu();
                if (!TryReadInt(out int choice))
                {
                    Console.WriteLine("Ошибка ввода. Введите номер пункта меню.");
                    continue;
                }

                if (choice == MenuExit)
                {
                    gh.SaveState();
                    Console.WriteLine("Состояние сохранено. Завершение работы системы.");
                    break;
                }

                try
                {
                    switch (choice)
                    {
                        case MenuStatus:
                            PrintStatus(gh);
                            break;

                        case MenuRunCycle:
                            gh.RunControlCycle();
                            gh.SaveState();
                            Console.WriteLine($"Опрос #{gh.CurrentCycle} выполнен (текущий день: {gh.CurrentDay}).");
                            break;

                        case MenuPlantCrop:
                            HandlePlantCrop(gh);
                            break;

                        case MenuSetTargetClimate:
                            HandleSetTargetClimate(gh);
                            break;

                        case MenuCollectHarvest:
                            HandleCollectHarvest(gh);
                            break;

                        case MenuRemovePlant:
                            HandleRemovePlant(gh);
                            break;

                        case MenuService:
                            HandleService(gh);
                            break;

                        case MenuToggleSensorMode:
                            HandleToggleSensorMode(gh);
                            break;

                        case MenuManualActuator:
                            HandleManualActuator(gh);
                            break;

                        case MenuViewLog:
                            HandleViewLog(gh);
                            break;

                        case MenuResetState:
                            gh.ResetState();
                            Console.WriteLine("Состояние теплицы и журнал событий сброшены в начальное состояние.");
                            break;

                        default:
                            Console.WriteLine("Неизвестный пункт меню.");
                            break;
                    }
                }
                catch (GreenhouseException ex)
                {
                    Console.WriteLine($"\n[ОШИБКА]: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Критическая ошибка инициализации: {ex.Message}");
            return 1;
        }

        return 0;
    }

    private static void PrintMenu()
    {
        Console.Write(
            "\n======================================================\n" +
            "   АВТОМАТИЗИРОВАННАЯ ТЕПЛИЦА: ПАНЕЛЬ АГРОНОМА\n" +
            "======================================================\n" +
            "1. Показать состояние теплицы\n" +
            "2. Провести цикл контроля (1 опрос; 2 опроса = 1 день)\n" +
            "3. Высадить новую культуру (слотов: 4)\n" +
            "4. Задать целевые параметры микроклимата\n" +
            "5. Собрать урожай (по коду растения)\n" +
            "6. Убрать перезревшее / увядшее растение (освободить слот)\n" +
            "7. Обслужить оборудование и пополнить запасы\n" +
            "8. Переключить режим работы датчиков (Обычный <-> Экономный)\n" +
            "9. Принудительно запустить исполнительную систему\n" +
            "10. Посмотреть журнал событий\n" +
            "11. Сбросить сохранение (начать новую теплицу)\n" +
            "0. Сохранить и выйти\n" +
            "Выберите действие: ");
    }

    private static void PrintStatus(Greenhouse gh)
    {
        var climate = gh.Microclimate;
        var res = gh.Consumables;
        var inv = CultureInfo.InvariantCulture;

        Console.WriteLine(
            $"\n--- ТЕПЛИЦА «{gh.Name}» (День: {gh.CurrentDay}, проведено опросов: {gh.CurrentCycle}) ---");

        Console.WriteLine("[Микроклимат (Текущее / Целевое)]");
        Console.WriteLine($"  Температура:  {climate.CurrentTemperature.ToString("F1", inv)} / {climate.TargetTemperature.ToString("F1", inv)} °C");
        Console.WriteLine($"  Влажность:    {climate.CurrentHumidity.ToString("F1", inv)} / {climate.TargetHumidity.ToString("F1", inv)} %");
        Console.WriteLine($"  Освещённость: {climate.CurrentLight.ToString("F1", inv)} / {climate.TargetLight.ToString("F1", inv)} лк");
        Console.WriteLine($"  Удобрения:    {climate.CurrentFertilizer.ToString("F1", inv)} / {climate.TargetFertilizer.ToString("F1", inv)} %");

        Console.WriteLine("\n[Ресурсы и учёт затрат]");
        Console.WriteLine($"  Вода в баке:  {res.WaterLevel.ToString("F1", inv)} / {res.TankCapacity.ToString("F1", inv)} л");
        Console.WriteLine($"  Удобрения:    {res.FertilizerLevel.ToString("F1", inv)} кг");
        Console.WriteLine($"  Накопленные расходы: {res.TotalExpenses.ToString("F2", inv)} руб.");

        Console.WriteLine("\n[Датчики]");
        foreach (var s in gh.Sensors)
        {
            Console.WriteLine(
                $"  #{s.InventoryId} | {s.Name} | Заряд: {s.BatteryLevel.ToString("F1", inv)}% | Режим: {s.CurrentModeName}");
        }

        Console.WriteLine($"\n[Посадочные слоты ({gh.Plants.Count} / {Greenhouse.MaxPlantSlots})]");
        if (gh.Plants.Count == 0)
        {
            Console.WriteLine("  Слоты пусты.");
        }
        else
        {
            foreach (var p in gh.Plants)
            {
                string harvestMark = p.CanBeRemoved ? " [Требует уборки]" : string.Empty;
                Console.WriteLine(
                    $"  Код #{p.Id} | {p.CropName}" +
                    $" | Фаза: {p.Phase.ToDisplayString()}" +
                    $" | Здоровье: {p.HealthIndex}%" +
                    $" | Срок: {p.GrowthDaysToHarvest} дн." +
                    $" | Себестоимость: {p.AccumulatedCost.ToString("F2", inv)} руб.{harvestMark}");
            }
        }
    }

    private static void HandlePlantCrop(Greenhouse gh)
    {
        var inv = CultureInfo.InvariantCulture;
        bool wasEmpty = gh.Plants.Count == 0;
        if (!wasEmpty)
        {
            var climate = gh.Microclimate;
            Console.WriteLine(
                "\nВнимание! В теплице уже растут культуры. Текущий целевой микроклимат:\n" +
                $"  T: {climate.TargetTemperature.ToString("F1", inv)}°C, " +
                $"Влажн: {climate.TargetHumidity.ToString("F1", inv)}%, " +
                $"Свет: {climate.TargetLight.ToString("F1", inv)} лк, " +
                $"Удобр: {climate.TargetFertilizer.ToString("F1", inv)}%");
        }

        Console.Write("Введите название высаживаемой культуры: ");
        string cropName = ReadUtf8Line().Trim();

        Console.Write("Введите срок созревания в днях (не менее 2, например 3): ");
        if (!TryReadInt(out int growthDays))
        {
            throw new GreenhouseException("Некорректный срок созревания.");
        }

        Console.Write("Задайте нужную температуру для культуры (°C): ");
        if (!TryReadDouble(out double temp))
        {
            throw new GreenhouseException("Некорректная температура.");
        }

        Console.Write("Задайте нужную влажность почвы (%): ");
        if (!TryReadDouble(out double humidity))
        {
            throw new GreenhouseException("Некорректная влажность.");
        }

        Console.Write("Задайте нужную освещённость (лк): ");
        if (!TryReadDouble(out double light))
        {
            throw new GreenhouseException("Некорректная освещённость.");
        }
        Console.Write("Задайте нужный уровень удобрений (%): ");
        if (!TryReadDouble(out double fertilizer))
        {
            throw new GreenhouseException("Некорректный уровень удобрений.");
        }
        var prefs = new ClimatePreferences(temp, humidity, light, fertilizer);
        gh.PlantCrop(cropName, growthDays, prefs);
        gh.SaveState();
        Console.WriteLine($"Культура «{cropName}» успешно высажена!");
        if (wasEmpty)
        {
            Console.WriteLine("Параметры микроклимата теплицы автоматически настроены под эту культуру.");
        }
    }
    private static void HandleSetTargetClimate(Greenhouse gh)
    {
        var climate = gh.Microclimate;
        var inv = CultureInfo.InvariantCulture;
        Console.WriteLine(
        $"\nТекущие целевые параметры: T={climate.TargetTemperature.ToString("F1", inv)}°C, " +
        $"Влажн={climate.TargetHumidity.ToString("F1", inv)}%, " +
        $"Свет={climate.TargetLight.ToString("F1", inv)} лк, " +
        $"Удобр={climate.TargetFertilizer.ToString("F1", inv)}%");
        Console.Write("Введите новую целевую температуру (°C): ");
        if (!TryReadDouble(out double temp))
        {
            throw new GreenhouseException("Некорректная температура.");
        }
        Console.Write("Введите новую целевую влажность (%): ");
        if (!TryReadDouble(out double humidity))
        {
            throw new GreenhouseException("Некорректная влажность.");
        }
        Console.Write("Введите новую целевую освещённость (лк): ");
        if (!TryReadDouble(out double light))
        {
            throw new GreenhouseException("Некорректная освещённость.");
        }
        Console.Write("Введите новый целевой уровень удобрений (%): ");
        if (!TryReadDouble(out double fertilizer))
        {
            throw new GreenhouseException("Некорректный уровень удобрений.");
        }
        gh.SetTargetMicroclimate(temp, humidity, light, fertilizer);
        gh.SaveState();
        Console.WriteLine("Целевые параметры микроклимата успешно обновлены!");
    }
    private static void HandleCollectHarvest(Greenhouse gh)
    {
        if (gh.Plants.Count == 0)
        {
            throw new GreenhouseException("В теплице пока нет высаженных растений.");
        }
        Console.WriteLine("\n[Растения в теплице]");
        foreach (var p in gh.Plants)
        {
            string readyStatus = p.IsReadyForHarvest ? " [Готово к сбору]" : " [Не готово]";
            Console.WriteLine($"  Код #{p.Id} — {p.CropName} | Статус: {p.Phase.ToDisplayString()}{readyStatus}");
        }
        Console.Write("Введите код растения для сбора: ");
        if (!TryReadInt(out int plantId))
        {
            throw new GreenhouseException("Некорректный код растения.");
        }
        Console.Write("Введите дату сбора в формате ДД.ММ.ГГГГ (например, 22.12.2026): ");
        string date = ReadUtf8Line().Trim();
        if (!IsValidDate(date))
        {
            throw new GreenhouseException("Некорректная дата. Используйте реальную дату в формате ДД.ММ.ГГГГ.");
        }
        Console.Write("Введите массу собранного урожая (кг): ");
        if (!TryReadDouble(out double weightKg) || weightKg <= 0.0)
        {
            throw new GreenhouseException("Масса урожая должна быть больше нуля.");
        }
        Console.Write("Введите рыночную цену продажи за 1 кг (руб.): ");
        if (!TryReadDouble(out double marketPricePerKg) || marketPricePerKg <= 0.0)
        {
            throw new GreenhouseException("Цена за 1 кг должна быть больше нуля.");
        }
        var harvest = gh.CollectHarvest(plantId, date, weightKg);
        gh.SaveState();
        var inv = CultureInfo.InvariantCulture;
        Console.WriteLine(
        "\n--- УРОЖАЙ СОБРАН ---\n" +
        $"  Дата:              {harvest.HarvestDate}\n" +
        $"  Сортность:         {harvest.Grade}\n" +
        $"  Масса:             {harvest.WeightKg.ToString("F2", inv)} кг\n" +
        $"  Цена за 1 кг:      {marketPricePerKg.ToString("F2", inv)} руб.\n" +
        $"  Себестоимость:     {harvest.TotalCost.ToString("F2", inv)} руб.\n" +
        $"  Расчётная прибыль: {harvest.CalculateProfit(marketPricePerKg).ToString("F2", inv)} руб.\n" +
        "  Посадочный слот освобождён.");
    }
    private static void HandleRemovePlant(Greenhouse gh)
    {
        if (gh.Plants.Count == 0)
        {
            throw new GreenhouseException("В теплице пока нет высаженных растений.");
        }
        Console.WriteLine("\n[Растения в теплице]");
        foreach (var p in gh.Plants)
        {
            string removeStatus = p.CanBeRemoved ? " [Можно убрать]" : " [Ещё растёт]";
            Console.WriteLine($"  Код #{p.Id} — {p.CropName} | Статус: {p.Phase.ToDisplayString()}{removeStatus}");
        }
        Console.Write("Введите код растения для уборки: ");
        if (!TryReadInt(out int plantId))
        {
            throw new GreenhouseException("Некорректный код растения.");
        }
        gh.RemovePlant(plantId);
        gh.SaveState();
        Console.WriteLine("Растение убрано, посадочный слот освобождён!");
    }
    private static void HandleService(Greenhouse gh)
    {
        var res = gh.Consumables;
        var inv = CultureInfo.InvariantCulture;
        Console.WriteLine(
        "\n[Текущие запасы перед обслуживанием]\n" +
        $"  Вода в баке: {res.WaterLevel.ToString("F1", inv)} / {res.TankCapacity.ToString("F1", inv)} л\n" +
        $"  Удобрения:   {res.FertilizerLevel.ToString("F1", inv)} кг");
        Console.Write("Сколько литров воды долить в бак (0 — не доливать)? ");
        if (!TryReadDouble(out double water) || water < 0.0)
        {
            throw new GreenhouseException("Объём воды должен быть неотрицательным числом.");
        }
        Console.Write("Сколько кг удобрений добавить в дозатор (0 — не добавлять)? ");
        if (!TryReadDouble(out double fert) || fert < 0.0)
        {
            throw new GreenhouseException("Масса удобрений должна быть неотрицательным числом.");
        }
        gh.ServiceEquipment(water, fert);
        gh.SaveState();
        Console.WriteLine("Обслуживание завершено: батареи 100%, все датчики переведены в Обычный режим, запасы пополнены.");
    }
    private static void HandleToggleSensorMode(Greenhouse gh)
    {
        Console.WriteLine("\n[Текущие режимы датчиков]");
        foreach (var s in gh.Sensors)
        {
            Console.WriteLine($"  #{s.InventoryId} — {s.Name} [{s.CurrentModeName}]");
        }
        Console.Write(
        "\nВыберите действие:\n" +
        $"  {SensorModeSingle} — переключить один датчик по номеру\n" +
        $"  {SensorModeAllEco} — перевести ВСЕ датчики в Экономный режим\n" +
        $"  {SensorModeAllStandard} — перевести ВСЕ датчики в Обычный режим\n" +
        "Ваш выбор: ");
        if (!TryReadInt(out int modeChoice))
        {
            throw new GreenhouseException("Некорректный выбор режима.");
        }
        switch (modeChoice)
        {
            case SensorModeSingle:
                Console.Write("Введите инвентарный номер датчика: ");
                if (!TryReadInt(out int sensorId))
                {
                    throw new GreenhouseException("Некорректный номер датчика.");
                }
                gh.ToggleSensorMode(sensorId);
                Console.WriteLine("Режим выбранного датчика переключён.");
                break;
            case SensorModeAllEco:
                gh.SetAllSensorsMode(ecoMode: true);
                Console.WriteLine("Все датчики переведены в Экономный режим.");
                break;
            case SensorModeAllStandard:
                gh.SetAllSensorsMode(ecoMode: false);
                Console.WriteLine("Все датчики переведены в Обычный режим.");
                break;
            default:
                throw new GreenhouseException("Неизвестный вариант выбора (введите 1, 2 или 3).");
        }
        gh.SaveState();
    }
    private static void HandleManualActuator(Greenhouse gh)
    {
        Console.WriteLine("\nИсполнительные системы (эффект при интенсивности 1.0):");
        foreach (var a in gh.Actuators)
        {
            string readyText = a.IsOperational ? " [Готова]" : " [Неисправна]";
            string hint = a.Code switch
            {
                ActuatorWateringCode => " -> +4.0% влажн. (расход: 5.0 л воды, 0.2 кВтч)",
                ActuatorHeatingCode => " -> +1.5 °C (расход: 1.5 кВтч)",
                ActuatorCoolingCode => " -> -1.5 °C (расход: 1.1 кВтч)",
                ActuatorLightingCode => " -> +150 лк света (расход: 0.8 кВтч)",
                ActuatorFertilizerCode => " -> +1.0% удобр. (расход: 0.25 кг удобр., 0.15 кВт*ч)",
                _ => string.Empty
            };
            Console.WriteLine($"  Код #{a.Code} — {a.Name}{readyText}{hint}");
        }
        Console.Write("Введите код системы: ");
        if (!TryReadInt(out int code))
        {
            throw new GreenhouseException("Некорректный код системы.");
        }
        Console.Write("Введите интенсивность (множитель мощности, например 1.0 или 2.0): ");
        if (!TryReadDouble(out double intensity) || intensity <= 0.0)
        {
            throw new GreenhouseException("Интенсивность работы должна быть больше нуля.");
        }
        var climateBefore = gh.Microclimate;
        double oldTemp = climateBefore.CurrentTemperature;
        double oldHum = climateBefore.CurrentHumidity;
        double oldLight = climateBefore.CurrentLight;
        double oldFert = climateBefore.CurrentFertilizer;
        double oldExpenses = gh.Consumables.TotalExpenses;
        gh.RunActuatorManually(code, intensity);
        gh.SaveState();
        var climateAfter = gh.Microclimate;
        double costSpent = gh.Consumables.TotalExpenses - oldExpenses;
        var inv = CultureInfo.InvariantCulture;
        Console.WriteLine(
        "\n--- РЕЗУЛЬТАТ РУЧНОГО ЗАПУСКА ---\n" +
        $"  Температура:  {oldTemp.ToString("F1", inv)} -> {climateAfter.CurrentTemperature.ToString("F1", inv)} °C\n" +
        $"  Влажность:    {oldHum.ToString("F1", inv)} -> {climateAfter.CurrentHumidity.ToString("F1", inv)} %\n" +
        $"  Освещённость: {oldLight.ToString("F1", inv)} -> {climateAfter.CurrentLight.ToString("F1", inv)} лк\n" +
        $"  Удобрения:    {oldFert.ToString("F1", inv)} -> {climateAfter.CurrentFertilizer.ToString("F1", inv)} %\n" +
        $"  Стоимость операции: {costSpent.ToString("F2", inv)} руб.");
    }
    private static void HandleViewLog(Greenhouse gh)
    {
        Console.Write(
        $"Показать: {LogFilterAll} — весь журнал, " +
        $"{LogFilterCritical} — только критические предупреждения: ");
        if (!TryReadInt(out int filterChoice) ||
        (filterChoice != LogFilterAll && filterChoice != LogFilterCritical))
        {
            throw new GreenhouseException("Введите 1 (весь журнал) или 2 (критические).");
        }
        if (filterChoice == LogFilterCritical)
        {
            var critical = gh.EventLog.GetCriticalEntries();
            Console.WriteLine($"\n--- КРИТИЧЕСКИЕ ПРЕДУПРЕЖДЕНИЯ ({critical.Count}) ---");
            foreach (var entry in critical)
            {
                int day = (entry.CycleNumber / Plant.PollsPerDay) + Greenhouse.FirstDay;
                Console.WriteLine($"[День {day}, опрос #{entry.CycleNumber}] [!] {entry.Message}");
            }
        }
        else
        {
            var all = gh.EventLog.AllEntries;
            Console.WriteLine($"\n--- ЖУРНАЛ СОБЫТИЙ ({all.Count}) ---");
            foreach (var entry in all)
            {
                int day = (entry.CycleNumber / Plant.PollsPerDay) + Greenhouse.FirstDay;
                string tag = entry.IsCritical ? "[!] " : "[ИНФО] ";
                Console.WriteLine($"[День {day}, опрос #{entry.CycleNumber}] {tag}{entry.Message}");
            }
        }
    }
    private static bool TryReadInt(out int value)
    {
        string? input = Console.ReadLine();
        return int.TryParse(input?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
    private static bool TryReadDouble(out double value)
    {
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input))
        {
            value = 0.0;
            return false;
        }
        string normalized = input.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }
    private static bool IsValidDate(string date)
    {
        if (date.Length != DateLength || date[FirstDotPos] != '.' || date[SecondDotPos] != '.')
        {
            return false;
        }
        for (int i = 0; i < DateLength; i++)
        {
            if (i == FirstDotPos || i == SecondDotPos)
            {
                continue;
            }
            if (!char.IsDigit(date[i]))
            {
                return false;
            }
        }
        int day = int.Parse(date.AsSpan(0, 2), CultureInfo.InvariantCulture);
        int month = int.Parse(date.AsSpan(3, 2), CultureInfo.InvariantCulture);
        int year = int.Parse(date.AsSpan(6, 4), CultureInfo.InvariantCulture);
        if (year < MinYear || year > MaxYear || month < 1 || month > 12)
        {
            return false;
        }
        int maxDays = DateTime.DaysInMonth(year, month);
        return day >= 1 && day <= maxDays;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int nStdHandle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool ReadConsoleW(
        IntPtr hConsoleInput,
        [Out] char[] lpBuffer,
        uint nNumberOfCharsToRead,
        out uint lpNumberOfCharsRead,
        IntPtr pInputControl);

    private static string ReadUtf8Line()
    {
        if (OperatingSystem.IsWindows() && !Console.IsInputRedirected)
        {
            const int stdInputHandle = -10;
            IntPtr handle = GetStdHandle(stdInputHandle);
            char[] buffer = new char[512];
            if (ReadConsoleW(handle, buffer, (uint)buffer.Length, out uint charsRead, IntPtr.Zero) && charsRead > 0)
            {
                return new string(buffer, 0, (int)charsRead).TrimEnd('\r', '\n', '\0');
            }
        }

        using var stream = Console.OpenStandardInput();
        var bytes = new List<byte>();
        int b;
        while ((b = stream.ReadByte()) != -1)
        {
            if (b == '\n')
            {
                break;
            }
            if (b != '\r' && b != 0)
            {
                bytes.Add((byte)b);
            }
        }

        if (bytes.Count == 0)
        {
            return string.Empty;
        }

        byte[] raw = bytes.ToArray();
        try
        {
            var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            return strictUtf8.GetString(raw);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(raw);
        }
    }
}
