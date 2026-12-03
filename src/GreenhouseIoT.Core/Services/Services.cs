using GreenhouseIoT.Domain;

namespace GreenhouseIoT.Core.Services;

/// <summary>
/// Центральный "интеллектуальный" узел: получает показание, сравнивает с порогом,
/// прогоняет через зарегистрированные стратегии и решает, нужно ли менять
/// состояние исполнительных механизмов или поднимать оповещение.
/// </summary>
public class DecisionEngine
{
    private readonly IRepository<ThresholdSetting> _thresholds;
    private readonly List<IControlStrategy> _strategies;
    private readonly Dictionary<ActuatorType, bool> _lastCommandState = new();

    public event EventHandler<ActuatorCommand>? CommandIssued;
    public event EventHandler<Alert>? AlertIssued;

    public DecisionEngine(IRepository<ThresholdSetting> thresholds, IEnumerable<IControlStrategy> strategies)
    {
        _thresholds = thresholds;
        _strategies = strategies.ToList();
    }

    public void Process(SensorReading reading)
    {
        var threshold = _thresholds.GetAll().FirstOrDefault(t => t.SensorType == reading.SensorType);
        if (threshold is null) return;

        if (!threshold.IsWithinRange(reading.Value))
        {
            var severity = IsCritical(reading, threshold) ? AlertSeverity.Critical : AlertSeverity.Warning;
            AlertIssued?.Invoke(this, new Alert(
                severity,
                $"{reading.SensorType} = {reading.Value:F1}{reading.Unit} вне диапазона [{threshold.MinValue:F1}; {threshold.MaxValue:F1}]",
                reading.SensorType));
        }

        foreach (var strategy in _strategies.Where(s => s.Trigger == reading.SensorType))
        {
            var command = strategy.Evaluate(reading, threshold);
            if (command is null) continue;
            if (_lastCommandState.TryGetValue(command.Actuator, out var last) && last == command.TurnOn) continue;

            _lastCommandState[command.Actuator] = command.TurnOn;
            CommandIssued?.Invoke(this, command);
        }
    }

    private static bool IsCritical(SensorReading r, ThresholdSetting t)
    {
        double span = t.MaxValue - t.MinValue;
        return r.Value < t.MinValue - span * 0.2 || r.Value > t.MaxValue + span * 0.2;
    }
}

/// <summary>
/// Хранит недавние и исторические оповещения. Очередь — для "последних N на экране",
/// стек — для истории в порядке "самое новое сверху" (демонстрация разных коллекций).
/// </summary>
public class AlertService : INotifier
{
    private const int MaxRecent = 50;
    private readonly Queue<Alert> _recent = new();
    private readonly Stack<Alert> _history = new();

    public event EventHandler<Alert>? AlertRaised;

    public IReadOnlyCollection<Alert> Recent => _recent;
    public IReadOnlyCollection<Alert> History => _history;

    public void Notify(Alert alert)
    {
        _recent.Enqueue(alert);
        if (_recent.Count > MaxRecent) _recent.Dequeue();
        _history.Push(alert);
        AlertRaised?.Invoke(this, alert);
    }
}
