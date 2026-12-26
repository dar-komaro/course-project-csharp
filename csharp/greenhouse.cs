#nullable enable

using System.Globalization;
using System.Text;

namespace GreenhouseSystem;

public readonly record struct ClimatePreferences(
    double Temperature,
    double Humidity,
    double Light,
    double Fertilizer);

public sealed class Greenhouse
{
    public const int MaxPlantSlots = 4;
    public const int FirstDay = 1;

    private const double DefaultTemp = 22.0;
    private const double DefaultHumidity = 65.0;
    private const double DefaultLight = 600.0;
    private const double DefaultFertilizer = 10.0;

    private const double MinValidTemp = -50.0;
    private const double MaxValidTemp = 60.0;
    private const double MaxValidHumidity = 100.0;
    private const double MaxValidFertilizer = 100.0;

    private const double MaxTempDiff = 2.5;
    private const double MaxHumidityDiff = 7.0;
    private const double MaxLightDiff = 100.0;
    private const double MaxFertilizerDiff = 1.5;

    private const double InitialWater = 120.0;
    private const double TankCapacity = 200.0;
    private const double InitialFertilizer = 25.0;

    private const double LowBatteryThreshold = 20.0;

    private const double HumidityDeviationTrigger = -5.0;
    private const double TempLowTrigger = -2.0;
    private const double TempHighTrigger = 2.0;
    private const double LightDeviationTrigger = -80.0;
    private const double FertilizerDeviationTrigger = -1.0;

    private const double HumidityStepDivisor = 4.0;
    private const double TempStepDivisor = 1.5;
    private const double LightStepDivisor = 150.0;
    private const double FertilizerStepDivisor = 1.0;
    private const double MinCorrectionIntensity = 1.0;

    private const double NaturalHumidityDrop = 4.5;
    private const double NaturalTempDrift = 0.8;
    private const double NaturalLightDrop = 50.0;
    private const double NaturalFertilizerDrop = 0.6;

    private readonly Tariff _tariff;
    private readonly List<Plant> _plants = new();
    private readonly List<BaseSensor> _sensors = new();
    private readonly List<BaseActuator> _actuators = new();
    private readonly Action<BaseSensor, EventLog, int> _onLowBatteryCallback;

    public string Name { get; private set; }
    public int CurrentCycle { get; private set; }
    public int CurrentDay => (CurrentCycle / Plant.PollsPerDay) + FirstDay;

    public Microclimate Microclimate { get; private set; }
    public Consumables Consumables { get; private set; }
    public EventLog EventLog { get; private set; }

    public IReadOnlyList<Plant> Plants => _plants;
    public IReadOnlyList<BaseSensor> Sensors => _sensors;
    public IReadOnlyList<BaseActuator> Actuators => _actuators;

    public Greenhouse(string name, Tariff tariff)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new GreenhouseException("Название теплицы не может быть пустым.");
        }

        Name = name;
        CurrentCycle = 0;
        _tariff = tariff ?? throw new GreenhouseException("Тариф не может быть пустым.");

        Microclimate = new Microclimate(DefaultTemp, DefaultHumidity, DefaultLight, DefaultFertilizer);
        Consumables = new Consumables(InitialWater, TankCapacity, InitialFertilizer);
        EventLog = new EventLog();

        InitializeDefaultEquipment();

        _onLowBatteryCallback = static (sensor, log, cycle) =>
        {
            if (sensor.BatteryLevel > 0.0 &&
                sensor.BatteryLevel < LowBatteryThreshold &&
                sensor.CurrentModeName != "Экономный")
            {
                sensor.SetStrategy(new EcoMode());
                log.AddEntry(
                    cycle,
                    $"Низкий заряд датчика «{sensor.Name}» (<20%). Автоматически включён Экономный режим.",
                    isCritical: true);
            }
        };

        if (EventLog.AllEntries.Count == 0)
        {
            EventLog.AddEntry(CurrentCycle, $"Теплица «{Name}» готова к работе (слотов: 4).");
        }
    }

    public void PlantCrop(string cropName, int growthDaysToHarvest, ClimatePreferences preferences)
    {
        if (string.IsNullOrWhiteSpace(cropName))
        {
            throw new GreenhouseException("Название культуры не может быть пустым.");
        }

        ValidatePhysicalBounds(preferences);

        if (_plants.Count >= MaxPlantSlots)
        {
            EventLog.AddEntry(
                CurrentCycle,
                $"Отказ высадки «{cropName}»: все 4 слота заняты.",
                isCritical: true);
            throw new GreenhouseException("В теплице нет свободных посадочных слотов (максимум 4).");
        }

        if (_plants.Count == 0)
        {
            var plant = new Plant(cropName, growthDaysToHarvest);
            _plants.Add(plant);

            Microclimate.SetTargetValues(
                preferences.Temperature,
                preferences.Humidity,
                preferences.Light,
                preferences.Fertilizer);
            Microclimate.UpdateReading("temperature", preferences.Temperature);
            Microclimate.UpdateReading("humidity", preferences.Humidity);
            Microclimate.UpdateReading("light", preferences.Light);
            Microclimate.UpdateReading("fertilizer", preferences.Fertilizer);

            EventLog.AddEntry(
                CurrentCycle,
                $"Высажена первая культура «{cropName}» (код #{plant.Id}). Параметры микроклимата обновлены под неё.");
        }
        else
        {
            if (!IsCompatibleWithCurrentTarget(preferences))
            {
                string reason =
                    $"Невозможно высадить данную культуру («{cropName}»), так как она погибнет из-за различия микроклимата с уже растущими растениями.";
                EventLog.AddEntry(CurrentCycle, reason, isCritical: true);
                throw new GreenhouseException(reason);
            }

            var plant = new Plant(cropName, growthDaysToHarvest);
            _plants.Add(plant);

            EventLog.AddEntry(
                CurrentCycle,
                $"Высажена культура «{cropName}» (код #{plant.Id}, срок созревания: {growthDaysToHarvest} дн.).");
        }
    }

    public void SetTargetMicroclimate(double temp, double humidity, double light, double fertilizer)
    {
        var newPrefs = new ClimatePreferences(temp, humidity, light, fertilizer);
        ValidatePhysicalBounds(newPrefs);

        if (_plants.Count > 0 && !IsCompatibleWithCurrentTarget(newPrefs))
        {
            const string reason = "Нельзя поменять параметры микроклимата, так как растущие в теплице культуры погибнут.";
            EventLog.AddEntry(CurrentCycle, reason, isCritical: true);
            throw new GreenhouseException(reason);
        }

        Microclimate.SetTargetValues(temp, humidity, light, fertilizer);
        EventLog.AddEntry(CurrentCycle, "Агроном обновил целевые параметры микроклимата.");
    }

    public void RunControlCycle()
    {
        CurrentCycle++;
        double cycleExpenses = 0.0;

        ApplyNaturalEnvironmentDrift();

        bool tempMeasured = false;
        bool humidityMeasured = false;
        bool lightMeasured = false;
        bool fertilizerMeasured = false;

        foreach (var sensor in _sensors)
        {
            try
            {
                _ = sensor.TakeMeasurement(Microclimate);
                double pollCost = _tariff.CalculatePollCost();
                Consumables.AddExpense(pollCost);
                cycleExpenses += pollCost;

                switch (sensor)
                {
                    case TemperatureSensor:
                        tempMeasured = true;
                        break;
                    case HumiditySensor:
                        humidityMeasured = true;
                        break;
                    case LightSensor:
                        lightMeasured = true;
                        break;
                    case FertilizerSensor:
                        fertilizerMeasured = true;
                        break;
                }

                _onLowBatteryCallback(sensor, EventLog, CurrentCycle);
            }
            catch (LowBatteryException ex)
            {
                EventLog.AddEntry(CurrentCycle, ex.Message, isCritical: true);
            }
        }

        var deviations = Microclimate.CalculateDeviations();

        foreach (var actuator in _actuators)
        {
            try
            {
                switch (actuator)
                {
                    case WateringSystem when humidityMeasured && deviations["humidity"] < HumidityDeviationTrigger:
                        {
                            double intensity = Math.Max(
                                MinCorrectionIntensity,
                                Math.Abs(deviations["humidity"]) / HumidityStepDivisor);
                            cycleExpenses += actuator.ExecuteCorrection(intensity, Microclimate, Consumables, _tariff);
                            EventLog.AddEntry(CurrentCycle, "Автополив выполнен.");
                            break;
                        }
                    case HeatingSystem when tempMeasured && deviations["temperature"] < TempLowTrigger:
                        {
                            double intensity = Math.Max(
                                MinCorrectionIntensity,
                                Math.Abs(deviations["temperature"]) / TempStepDivisor);
                            cycleExpenses += actuator.ExecuteCorrection(intensity, Microclimate, Consumables, _tariff);
                            EventLog.AddEntry(CurrentCycle, "Автообогрев выполнен.");
                            break;
                        }
                    case CoolingSystem when tempMeasured && deviations["temperature"] > TempHighTrigger:
                        {
                            double intensity = Math.Max(
                                MinCorrectionIntensity,
                                deviations["temperature"] / TempStepDivisor);
                            cycleExpenses += actuator.ExecuteCorrection(intensity, Microclimate, Consumables, _tariff);
                            EventLog.AddEntry(CurrentCycle, "Автовентиляция выполнена.");
                            break;
                        }
                    case LightingSystem when lightMeasured && deviations["light"] < LightDeviationTrigger:
                        {
                            double intensity = Math.Max(
                            MinCorrectionIntensity,
                            Math.Abs(deviations["light"]) / LightStepDivisor);
                            cycleExpenses += actuator.ExecuteCorrection(intensity, Microclimate, Consumables, _tariff);
                            EventLog.AddEntry(CurrentCycle, "Автодосветка выполнена.");
                            break;
                        }
                    case FertilizerSystem when fertilizerMeasured && deviations["fertilizer"] < FertilizerDeviationTrigger:
                        {
                            double intensity = Math.Max(
                            MinCorrectionIntensity,
                            Math.Abs(deviations["fertilizer"]) / FertilizerStepDivisor);
                            cycleExpenses += actuator.ExecuteCorrection(intensity, Microclimate, Consumables, _tariff);
                            EventLog.AddEntry(CurrentCycle, "Автовнесение удобрений выполнено.");
                            break;
                        }
                }
            }
            catch (GreenhouseException ex)
            {
                EventLog.AddEntry(CurrentCycle, ex.Message, isCritical: true);
            }
        }
        DistributeCycleCost(cycleExpenses);
        foreach (var plant in _plants)
        {
            GrowthPhase prevPhase = plant.Phase;
            plant.UpdateHealth(Microclimate);
            plant.AdvanceGrowthPhase();
            if (plant.IsReadyForHarvest && prevPhase != GrowthPhase.Fruiting)
            {
                EventLog.AddEntry(
                CurrentCycle,
                $"Урожай созрел: «{plant.CropName}» (код #{plant.Id}).");
            }
            else if (plant.CanBeRemoved && prevPhase != plant.Phase)
            {
                EventLog.AddEntry(
                CurrentCycle,
                $"Внимание: растение «{plant.CropName}» (код #{plant.Id}) перешло в фазу «{plant.Phase.ToDisplayString()}». Требуется ручная уборка для освобождения слота.",
                isCritical: true);
            }
        }
    }
    public Harvest CollectHarvest(int plantId, string harvestDate, double weightKg)
    {
        if (weightKg <= 0.0)
        {
            throw new GreenhouseException("Собранная масса урожая должна быть больше нуля.");
        }
        var plant = _plants.FirstOrDefault(p => p.Id == plantId)
        ?? throw new GreenhouseException($"Растение с кодом #{plantId} не найдено в теплице.");
        if (!plant.IsReadyForHarvest)
        {
            string reason = $"Сбор невозможен: растение #{plantId} находится в фазе «{plant.Phase.ToDisplayString()}».";
            EventLog.AddEntry(CurrentCycle, reason, isCritical: true);
            throw new HarvestNotReadyException(reason);
        }
        string grade = Harvest.DetermineGradeByHealth(plant.HealthIndex);
        var harvest = new Harvest(harvestDate, weightKg, plant.AccumulatedCost, grade);
        _plants.Remove(plant);
        string formattedWeight = weightKg.ToString("F1", CultureInfo.InvariantCulture);
        EventLog.AddEntry(
        CurrentCycle,
        $"Собран урожай «{plant.CropName}» ({formattedWeight} кг, {grade}). Посадочный слот освобождён.");
        return harvest;
    }
    public void RemovePlant(int plantId)
    {
        var plant = _plants.FirstOrDefault(p => p.Id == plantId)
        ?? throw new GreenhouseException($"Растение с кодом #{plantId} не найдено в теплице.");
        if (!plant.CanBeRemoved)
        {
            string reason = $"Невозможно убрать растение #{plantId}: оно ещё растёт (фаза «{plant.Phase.ToDisplayString()}»).";
            EventLog.AddEntry(CurrentCycle, reason, isCritical: true);
            throw new GreenhouseException(reason);
        }
        _plants.Remove(plant);
        EventLog.AddEntry(
        CurrentCycle,
        $"Агроном убрал растение «{plant.CropName}» (код #{plantId}). Посадочный слот освобождён.");
    }
    public void ServiceEquipment(double addWater, double addFertilizer)
    {
        if (addWater < 0.0 || addFertilizer < 0.0)
        {
            throw new GreenhouseException("Объём добавляемой воды и удобрений не может быть отрицательным.");
        }
        Consumables.Replenish(addWater, addFertilizer);
        foreach (var sensor in _sensors)
        {
            sensor.ReplaceBattery();
            sensor.SetStrategy(new StandardMode());
        }
        foreach (var actuator in _actuators)
        {
            actuator.Repair();
        }
        EventLog.AddEntry(
        CurrentCycle,
        "Агроном провёл обслуживание: батареи 100%, режим датчиков «Обычный», запасы пополнены.");
    }
    public void ToggleSensorMode(int inventoryId)
    {
        var sensor = _sensors.FirstOrDefault(s => s.InventoryId == inventoryId)
        ?? throw new GreenhouseException($"Датчик с инвентарным номером #{inventoryId} не найден.");
        IMeasurementStrategy nextStrategy = sensor.CurrentModeName == "Обычный"
        ? new EcoMode()
        : new StandardMode();
        sensor.SetStrategy(nextStrategy);
        EventLog.AddEntry(
        CurrentCycle,
        $"Режим датчика «{sensor.Name}» (#{inventoryId}) изменён на «{sensor.CurrentModeName}».");
    }
    public void SetAllSensorsMode(bool ecoMode)
    {
        foreach (var sensor in _sensors)
        {
            sensor.SetStrategy(ecoMode ? new EcoMode() : new StandardMode());
        }
        string modeTitle = ecoMode ? "Экономный" : "Обычный";
        EventLog.AddEntry(CurrentCycle, $"Все датчики теплицы переведены в режим «{modeTitle}».");
    }
    public void RunActuatorManually(int actuatorCode, double intensity)
    {
        var actuator = _actuators.FirstOrDefault(a => a.Code == actuatorCode)
        ?? throw new GreenhouseException($"Исполнительная система с кодом #{actuatorCode} не найдена.");
        double cost = actuator.ExecuteCorrection(intensity, Microclimate, Consumables, _tariff);
        DistributeCycleCost(cost);
        string formattedIntensity = intensity.ToString("F1", CultureInfo.InvariantCulture);
        EventLog.AddEntry(
        CurrentCycle,
        $"Ручной запуск: «{actuator.Name}» (интенсивность {formattedIntensity}).");
    }
    public void SaveState(string filePath = "greenhouse_state.txt")
    {
        var inv = CultureInfo.InvariantCulture;
        using var writer = new StreamWriter(filePath, append: false, Encoding.UTF8);
        writer.WriteLine($"{QuoteString(Name)} {CurrentCycle.ToString(inv)}");
        writer.WriteLine(string.Join(' ',
        Microclimate.CurrentTemperature.ToString(inv),
        Microclimate.TargetTemperature.ToString(inv),
        Microclimate.CurrentHumidity.ToString(inv),
        Microclimate.TargetHumidity.ToString(inv),
        Microclimate.CurrentLight.ToString(inv),
        Microclimate.TargetLight.ToString(inv),
        Microclimate.CurrentFertilizer.ToString(inv),
        Microclimate.TargetFertilizer.ToString(inv)));
        writer.WriteLine(string.Join(' ',
        Consumables.WaterLevel.ToString(inv),
        Consumables.FertilizerLevel.ToString(inv),
        Consumables.TotalExpenses.ToString(inv)));
        writer.WriteLine(_sensors.Count.ToString(inv));
        foreach (var sensor in _sensors)
        {
            writer.WriteLine($"{sensor.BatteryLevel.ToString(inv)} {QuoteString(sensor.CurrentModeName)}");
        }
        writer.WriteLine(_plants.Count.ToString(inv));
        foreach (var plant in _plants)
        {
            writer.WriteLine(string.Join(' ',
            QuoteString(plant.CropName),
            plant.GrowthDaysToHarvest.ToString(inv),
            plant.HealthIndex.ToString(inv),
            ((int)plant.Phase).ToString(inv),
            plant.CyclesInCurrentPhase.ToString(inv),
            plant.AccumulatedCost.ToString(inv)));
        }
    }
    public bool LoadState(string filePath = "greenhouse_state.txt")
    {
        if (!File.Exists(filePath))
        {
            return false;
        }
        var inv = CultureInfo.InvariantCulture;
        using var reader = new StreamReader(filePath, Encoding.UTF8);
        string? headerLine = reader.ReadLine();
        if (headerLine is null ||
        !TryParseQuotedAndTokens(headerLine, out string loadedName, out var headerRest) ||
        headerRest.Count != 1 ||
        !int.TryParse(headerRest[0], NumberStyles.Integer, inv, out int loadedCycle))
        {
            return false;
        }
        string? climateLine = reader.ReadLine();
        if (climateLine is null)
        {
            return false;
        }
        var climateParts = climateLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (climateParts.Length != 8 ||
        !double.TryParse(climateParts[0], NumberStyles.Float, inv, out double curTemp) ||
        !double.TryParse(climateParts[1], NumberStyles.Float, inv, out double tgtTemp) ||
        !double.TryParse(climateParts[2], NumberStyles.Float, inv, out double curHum) ||
        !double.TryParse(climateParts[3], NumberStyles.Float, inv, out double tgtHum) ||
        !double.TryParse(climateParts[4], NumberStyles.Float, inv, out double curLight) ||
        !double.TryParse(climateParts[5], NumberStyles.Float, inv, out double tgtLight) ||
        !double.TryParse(climateParts[6], NumberStyles.Float, inv, out double curFert) ||
        !double.TryParse(climateParts[7], NumberStyles.Float, inv, out double tgtFert))
        {
            return false;
        }
        string? consumablesLine = reader.ReadLine();
        if (consumablesLine is null)
        {
            return false;
        }
        var resParts = consumablesLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (resParts.Length != 3 ||
        !double.TryParse(resParts[0], NumberStyles.Float, inv, out double water) ||
        !double.TryParse(resParts[1], NumberStyles.Float, inv, out double fert) ||
        !double.TryParse(resParts[2], NumberStyles.Float, inv, out double expenses))
        {
            return false;
        }
        string? sensorCountLine = reader.ReadLine();
        if (sensorCountLine is null ||
        !int.TryParse(sensorCountLine.Trim(), NumberStyles.Integer, inv, out int sensorCount) ||
        sensorCount != _sensors.Count)
        {
            return false;
        }
        var loadedSensors = new List<(double Battery, string ModeName)>(sensorCount);
        for (int i = 0; i < sensorCount; i++)
        {
            string? sensorLine = reader.ReadLine();
            if (sensorLine is null)
            {
                return false;
            }
            int spacePos = sensorLine.IndexOf(' ');
            if (spacePos <= 0 ||
            !double.TryParse(sensorLine.AsSpan(0, spacePos), NumberStyles.Float, inv, out double battery) ||
            !TryUnquoteString(sensorLine.Substring(spacePos + 1).Trim(), out string modeName))
            {
                return false;
            }
            loadedSensors.Add((battery, modeName));
        }
        string? plantCountLine = reader.ReadLine();
        if (plantCountLine is null ||
        !int.TryParse(plantCountLine.Trim(), NumberStyles.Integer, inv, out int plantCount) ||
        plantCount < 0 || plantCount > MaxPlantSlots)
        {
            return false;
        }
        var loadedPlants = new List<Plant>(plantCount);
        for (int i = 0; i < plantCount; i++)
        {
            string? plantLine = reader.ReadLine();
            if (plantLine is null ||
            !TryParseQuotedAndTokens(plantLine, out string cropName, out var plantTokens) ||
            plantTokens.Count != 5 ||
            !int.TryParse(plantTokens[0], NumberStyles.Integer, inv, out int growthDays) ||
            !int.TryParse(plantTokens[1], NumberStyles.Integer, inv, out int health) ||
            !int.TryParse(plantTokens[2], NumberStyles.Integer, inv, out int phaseInt) ||
            !int.TryParse(plantTokens[3], NumberStyles.Integer, inv, out int cyclesInPhase) ||
            !double.TryParse(plantTokens[4], NumberStyles.Float, inv, out double accCost))
            {
                return false;
            }
            var plant = new Plant(cropName, growthDays);
            plant.RestoreState(health, (GrowthPhase)phaseInt, cyclesInPhase, accCost);
            loadedPlants.Add(plant);
        }
        Name = loadedName;
        CurrentCycle = loadedCycle;
        Microclimate.SetTargetValues(tgtTemp, tgtHum, tgtLight, tgtFert);
        Microclimate.UpdateReading("temperature", curTemp);
        Microclimate.UpdateReading("humidity", curHum);
        Microclimate.UpdateReading("light", curLight);
        Microclimate.UpdateReading("fertilizer", curFert);
        Consumables.RestoreState(water, fert, expenses);
        for (int i = 0; i < sensorCount; i++)
        {
            _sensors[i].SetBatteryLevel(loadedSensors[i].Battery);
            _sensors[i].SetStrategy(loadedSensors[i].ModeName == "Экономный"
            ? new EcoMode()
            : new StandardMode());
        }
        _plants.Clear();
        _plants.AddRange(loadedPlants);
        EventLog.AddEntry(CurrentCycle, $"Состояние теплицы восстановлено из файла «{filePath}».");
        return true;
    }
    public void ResetState(string filePath = "greenhouse_state.txt")
    {
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
        string logPath = EventLog.LogFilePath;
        if (!string.IsNullOrEmpty(logPath) && File.Exists(logPath))
        {
            File.Delete(logPath);
        }
        CurrentCycle = 0;
        _plants.Clear();
        Microclimate = new Microclimate(DefaultTemp, DefaultHumidity, DefaultLight, DefaultFertilizer);
        Consumables = new Consumables(InitialWater, TankCapacity, InitialFertilizer);
        EventLog = new EventLog(logPath);
        InitializeDefaultEquipment();
        EventLog.AddEntry(CurrentCycle, "Теплица сброшена в исходное состояние.");
    }
    private void InitializeDefaultEquipment()
    {
        _sensors.Clear();
        _sensors.Add(new TemperatureSensor());
        _sensors.Add(new HumiditySensor());
        _sensors.Add(new LightSensor());
        _sensors.Add(new FertilizerSensor());
        _actuators.Clear();
        _actuators.Add(new WateringSystem());
        _actuators.Add(new HeatingSystem());
        _actuators.Add(new CoolingSystem());
        _actuators.Add(new LightingSystem());
        _actuators.Add(new FertilizerSystem());
    }
    private static void ValidatePhysicalBounds(ClimatePreferences prefs)
    {
        if (prefs.Temperature < MinValidTemp || prefs.Temperature > MaxValidTemp ||
        prefs.Humidity < 0.0 || prefs.Humidity > MaxValidHumidity ||
        prefs.Light < 0.0 ||
        prefs.Fertilizer < 0.0 || prefs.Fertilizer > MaxValidFertilizer)
        {
            throw new GreenhouseException("Введены физически некорректные параметры микроклимата.");
        }
    }
    private bool IsCompatibleWithCurrentTarget(ClimatePreferences prefs) =>
    Math.Abs(prefs.Temperature - Microclimate.TargetTemperature) <= MaxTempDiff &&
    Math.Abs(prefs.Humidity - Microclimate.TargetHumidity) <= MaxHumidityDiff &&
    Math.Abs(prefs.Light - Microclimate.TargetLight) <= MaxLightDiff &&
    Math.Abs(prefs.Fertilizer - Microclimate.TargetFertilizer) <= MaxFertilizerDiff;
    private void ApplyNaturalEnvironmentDrift()
    {
        Microclimate.UpdateReading("humidity", Math.Max(0.0, Microclimate.CurrentHumidity - NaturalHumidityDrop));
        Microclimate.UpdateReading("temperature", Microclimate.CurrentTemperature + NaturalTempDrift);
        Microclimate.UpdateReading("light", Math.Max(0.0, Microclimate.CurrentLight - NaturalLightDrop));
        Microclimate.UpdateReading("fertilizer", Math.Max(0.0, Microclimate.CurrentFertilizer - NaturalFertilizerDrop));
    }
    private void DistributeCycleCost(double cycleCost)
    {
        if (_plants.Count == 0 || cycleCost <= 0.0)
        {
            return;
        }
        double costPerPlant = cycleCost / _plants.Count;
        foreach (var plant in _plants)
        {
            plant.AddAccumulatedCost(costPerPlant);
        }
    }
    private static string QuoteString(string value)
    {
        char bs = (char)92;
        char qt = (char)34;
        string sBs = bs.ToString();
        string sQt = qt.ToString();
        string escaped = value.Replace(sBs, sBs + sBs).Replace(sQt, sBs + sQt);
        return sQt + escaped + sQt;
    }

    private static bool TryUnquoteString(string token, out string result)
    {
        result = string.Empty;
        char bs = (char)92;
        char qt = (char)34;
        if (token.Length < 2 || token[0] != qt || token[token.Length - 1] != qt)
        {
            return false;
        }

        var sb = new StringBuilder(token.Length - 2);
        for (int i = 1; i < token.Length - 1; i++)
        {
            if (token[i] == bs && i + 1 < token.Length - 1)
            {
                i++;
            }

            sb.Append(token[i]);
        }

        result = sb.ToString();
        return true;
    }

    private static bool TryParseQuotedAndTokens(string line, out string quotedValue, out List<string> remainingTokens)
    {
        quotedValue = string.Empty;
        remainingTokens = new List<string>();
        char bs = (char)92;
        char qt = (char)34;

        int firstQuote = line.IndexOf(qt);
        if (firstQuote < 0)
        {
            return false;
        }

        var sb = new StringBuilder();
        int closingQuote = -1;
        for (int i = firstQuote + 1; i < line.Length; i++)
        {
            if (line[i] == bs && i + 1 < line.Length)
            {
                sb.Append(line[i + 1]);
                i++;
                continue;
            }

            if (line[i] == qt)
            {
                closingQuote = i;
                break;
            }

            sb.Append(line[i]);
        }

        if (closingQuote < 0)
        {
            return false;
        }

        quotedValue = sb.ToString();
        var parts = line.Substring(closingQuote + 1).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        remainingTokens.AddRange(parts);
        return true;
    }
}
