namespace GreenhouseIoT.Domain;

/// <summary>Абстракция любого датчика — не важно, что именно он измеряет и откуда берёт данные.</summary>
public interface ISensor
{
    string DeviceId { get; }
    SensorType Type { get; }
    SensorReading Read();
}

/// <summary>Абстракция любого исполнительного механизма (реле, насос, вентилятор...).</summary>
public interface IActuator
{
    ActuatorType Type { get; }
    bool IsOn { get; }
    void TurnOn();
    void TurnOff();
    event EventHandler<bool>? StateChanged;
}
