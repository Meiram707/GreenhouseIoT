namespace GreenhouseIoT.Domain;

/// <summary>
/// Универсальный репозиторий (CRUD). Реализуется и лёгким файловым JSON-хранилищем
/// (по умолчанию, работает без установки СУБД), и, опционально, SQLite —
/// остальной код от конкретной реализации не зависит (принцип инверсии зависимостей).
/// </summary>
public interface IRepository<T> where T : IEntity
{
    IReadOnlyList<T> GetAll();
    T? GetById(Guid id);
    void Add(T item);
    void Update(T item);
    void Delete(Guid id);
}

/// <summary>
/// Канал передачи данных между устройством (ESP32 / симулятор) и сервером.
/// По умолчанию реализован поверх TCP-сокетов и JSON-сообщений; та же абстракция
/// позволяет подставить реализацию на MQTT (например, через пакет MQTTnet),
/// не меняя ни одной строки в остальных слоях приложения.
/// </summary>
public interface IDataTransport : IDisposable
{
    event EventHandler<SensorReading>? ReadingReceived;
    event EventHandler<ActuatorCommand>? CommandReceived;
    Task StartAsync(CancellationToken ct = default);
    Task SendReadingAsync(SensorReading reading);
    Task SendCommandAsync(ActuatorCommand command);
}

/// <summary>Стратегия принятия решения: по показанию и порогу решает, нужно ли менять состояние механизма.</summary>
public interface IControlStrategy
{
    SensorType Trigger { get; }
    ActuatorType Target { get; }
    ActuatorCommand? Evaluate(SensorReading reading, ThresholdSetting threshold);
}

/// <summary>Источник оповещений для подсистем, которым важно о них узнавать (UI, лог, уведомления).</summary>
public interface INotifier
{
    event EventHandler<Alert>? AlertRaised;
    void Notify(Alert alert);
}
