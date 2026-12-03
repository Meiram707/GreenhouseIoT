namespace GreenhouseIoT.Domain;

/// <summary>Базовый контракт для всего, что хранится в репозитории (CRUD).</summary>
public interface IEntity
{
    Guid Id { get; }
}

public enum SensorType
{
    Temperature,
    Humidity,
    SoilMoisture,
    Light
}

public enum ActuatorType
{
    Fan,
    WaterPump,
    Heater,
    GrowLight
}

public enum AlertSeverity
{
    Info,
    Warning,
    Critical
}
