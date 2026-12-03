using GreenhouseIoT.Domain;

namespace GreenhouseIoT.Core.Strategies;

/// <summary>Если значение ниже минимума — включить механизм (например, полив при сухой почве).</summary>
public class BelowMinStrategy : IControlStrategy
{
    public SensorType Trigger { get; }
    public ActuatorType Target { get; }
    private readonly string _reason;

    public BelowMinStrategy(SensorType trigger, ActuatorType target, string reason)
    {
        Trigger = trigger;
        Target = target;
        _reason = reason;
    }

    public ActuatorCommand? Evaluate(SensorReading reading, ThresholdSetting threshold)
    {
        if (reading.SensorType != Trigger) return null;

        if (reading.Value < threshold.MinValue)
            return new ActuatorCommand(Target, true, _reason);

        double recoveryPoint = threshold.MinValue + (threshold.MaxValue - threshold.MinValue) * 0.3;
        if (reading.Value >= recoveryPoint)
            return new ActuatorCommand(Target, false, "значение восстановилось");

        return null;
    }
}

/// <summary>Если значение выше максимума — включить механизм (например, вентиляцию при перегреве).</summary>
public class AboveMaxStrategy : IControlStrategy
{
    public SensorType Trigger { get; }
    public ActuatorType Target { get; }
    private readonly string _reason;

    public AboveMaxStrategy(SensorType trigger, ActuatorType target, string reason)
    {
        Trigger = trigger;
        Target = target;
        _reason = reason;
    }

    public ActuatorCommand? Evaluate(SensorReading reading, ThresholdSetting threshold)
    {
        if (reading.SensorType != Trigger) return null;

        if (reading.Value > threshold.MaxValue)
            return new ActuatorCommand(Target, true, _reason);

        double recoveryPoint = threshold.MaxValue - (threshold.MaxValue - threshold.MinValue) * 0.3;
        if (reading.Value <= recoveryPoint)
            return new ActuatorCommand(Target, false, "значение восстановилось");

        return null;
    }
}
