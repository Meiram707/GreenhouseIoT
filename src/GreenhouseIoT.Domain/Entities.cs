using System.Text.Json.Serialization;

namespace GreenhouseIoT.Domain;

/// <summary>Одно показание одного датчика в один момент времени.</summary>
public class SensorReading : IEntity
{
    public Guid Id { get; private set; }
    public string DeviceId { get; }
    public SensorType SensorType { get; }
    public double Value { get; }
    public string Unit { get; }
    public DateTime Timestamp { get; }

    public SensorReading(string deviceId, SensorType sensorType, double value, string unit, DateTime? timestamp = null)
        : this(Guid.NewGuid(), deviceId, sensorType, value, unit, timestamp ?? DateTime.Now) { }

    [JsonConstructor]
    public SensorReading(Guid id, string deviceId, SensorType sensorType, double value, string unit, DateTime timestamp)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("DeviceId не может быть пустым", nameof(deviceId));
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ArgumentException("Некорректное значение показания", nameof(value));

        Id = id;
        DeviceId = deviceId;
        SensorType = sensorType;
        Value = value;
        Unit = unit;
        Timestamp = timestamp;
    }

    public override string ToString() => $"[{Timestamp:HH:mm:ss}] {DeviceId} · {SensorType} = {Value:F1}{Unit}";
}

/// <summary>Редактируемое правило допустимого диапазона для одного типа датчика (CRUD-сущность).</summary>
public class ThresholdSetting : IEntity
{
    public Guid Id { get; private set; }
    public SensorType SensorType { get; set; }
    public double MinValue { get; set; }
    public double MaxValue { get; set; }
    public string Description { get; set; } = string.Empty;

    public ThresholdSetting(SensorType sensorType, double minValue, double maxValue, string description)
        : this(Guid.NewGuid(), sensorType, minValue, maxValue, description) { }

    [JsonConstructor]
    public ThresholdSetting(Guid id, SensorType sensorType, double minValue, double maxValue, string description)
    {
        if (minValue >= maxValue)
            throw new ArgumentException("MinValue должен быть меньше MaxValue");

        Id = id;
        SensorType = sensorType;
        MinValue = minValue;
        MaxValue = maxValue;
        Description = description;
    }

    public bool IsWithinRange(double value) => value >= MinValue && value <= MaxValue;

    public override string ToString() => $"{SensorType}: [{MinValue:F1} – {MaxValue:F1}] — {Description}";
}

/// <summary>Оповещение о выходе показания за допустимый диапазон.</summary>
public class Alert : IEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public AlertSeverity Severity { get; }
    public SensorType? SensorType { get; }
    public string Message { get; }
    public DateTime Timestamp { get; }

    public Alert(AlertSeverity severity, string message, SensorType? sensorType = null)
    {
        Severity = severity;
        Message = message;
        SensorType = sensorType;
        Timestamp = DateTime.Now;
    }

    public override string ToString() => $"[{Severity}] {Timestamp:HH:mm:ss} — {Message}";
}

/// <summary>Команда управления одним исполнительным механизмом, передаваемая по сети устройству.</summary>
public class ActuatorCommand
{
    public ActuatorType Actuator { get; }
    public bool TurnOn { get; }
    public string Reason { get; }

    public ActuatorCommand(ActuatorType actuator, bool turnOn, string reason = "")
    {
        Actuator = actuator;
        TurnOn = turnOn;
        Reason = reason;
    }

    public override string ToString() => $"{Actuator} -> {(TurnOn ? "ON" : "OFF")} ({Reason})";
}
