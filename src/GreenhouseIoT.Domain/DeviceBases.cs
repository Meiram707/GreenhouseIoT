namespace GreenhouseIoT.Domain;

/// <summary>
/// Базовый класс для всех датчиков. Инкапсулирует общую логику чтения и валидации
/// показаний; конкретный физический смысл значения и его источник задаёт наследник.
/// </summary>
public abstract class SensorBase : ISensor
{
    public string DeviceId { get; }
    public SensorType Type { get; }
    public string Unit { get; }

    protected SensorBase(string deviceId, SensorType type, string unit)
    {
        DeviceId = deviceId;
        Type = type;
        Unit = unit;
    }

    /// <summary>Текущее физическое значение (из модели окружения или реального датчика).</summary>
    protected abstract double GetRawValue();

    /// <summary>Абсолютные физически допустимые границы — выход за них считается неисправностью датчика.</summary>
    protected abstract (double Min, double Max) PhysicalLimits { get; }

    public SensorReading Read()
    {
        double value = GetRawValue();
        var (min, max) = PhysicalLimits;
        if (value < min || value > max)
            throw new SensorOutOfRangeException(Type, value);

        return new SensorReading(DeviceId, Type, value, Unit);
    }
}

/// <summary>
/// Базовый класс исполнительных механизмов. Шаблонный метод TurnOn/TurnOff
/// гарантирует единообразную генерацию события StateChanged, а конкретное
/// "физическое" действие (включить насос, вентилятор и т.д.) описывает наследник.
/// </summary>
public abstract class ActuatorBase : IActuator
{
    public ActuatorType Type { get; }
    public bool IsOn { get; private set; }
    public event EventHandler<bool>? StateChanged;

    protected ActuatorBase(ActuatorType type) => Type = type;

    protected abstract void OnActivate();
    protected abstract void OnDeactivate();

    public void TurnOn()
    {
        if (IsOn) return;
        OnActivate();
        IsOn = true;
        StateChanged?.Invoke(this, true);
    }

    public void TurnOff()
    {
        if (!IsOn) return;
        OnDeactivate();
        IsOn = false;
        StateChanged?.Invoke(this, false);
    }
}
