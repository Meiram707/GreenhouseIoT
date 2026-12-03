using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using GreenhouseIoT.Domain;

namespace GreenhouseIoT.Core.Transport;

// ---------- DTO для сериализации по сети (разделены с доменными сущностями специально) ----------

internal class Envelope
{
    public string Type { get; set; } = "";
    public ReadingDto? Reading { get; set; }
    public CommandDto? Command { get; set; }
}

internal class ReadingDto
{
    public string DeviceId { get; set; } = "";
    public SensorType SensorType { get; set; }
    public double Value { get; set; }
    public string Unit { get; set; } = "";
    public DateTime Timestamp { get; set; }

    public static ReadingDto From(SensorReading r) => new()
    {
        DeviceId = r.DeviceId,
        SensorType = r.SensorType,
        Value = r.Value,
        Unit = r.Unit,
        Timestamp = r.Timestamp,
    };

    public SensorReading ToDomain() => new(DeviceId, SensorType, Value, Unit, Timestamp);
}

internal class CommandDto
{
    public ActuatorType Actuator { get; set; }
    public bool TurnOn { get; set; }
    public string Reason { get; set; } = "";

    public static CommandDto From(ActuatorCommand c) => new() { Actuator = c.Actuator, TurnOn = c.TurnOn, Reason = c.Reason };
    public ActuatorCommand ToDomain() => new(Actuator, TurnOn, Reason);
}

// ---------- Серверная сторона (хостится внутри WinForms-приложения) ----------

/// <summary>
/// Сервер протокола передачи данных: слушает TCP-порт, принимает подключение от
/// устройства (симулятора ESP32) и построчно разбирает JSON-сообщения (NDJSON).
/// Ту же роль в промышленной системе выполнял бы MQTT-брокер — здесь она
/// заменена простым TCP-сокетом, чтобы прототип работал без внешних сервисов.
/// </summary>
public class TcpServerTransport : IDataTransport
{
    private readonly int _port;
    private TcpListener? _listener;
    private TcpClient? _client;
    private StreamWriter? _writer;
    private CancellationTokenSource? _cts;

    public event EventHandler<SensorReading>? ReadingReceived;
    public event EventHandler<ActuatorCommand>? CommandReceived;

    public TcpServerTransport(int port) => _port = port;

    public Task StartAsync(CancellationToken ct = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _listener = new TcpListener(IPAddress.Loopback, _port);
        _listener.Start();
        _ = AcceptLoopAsync(_cts.Token);
        return Task.CompletedTask;
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                _client = await _listener!.AcceptTcpClientAsync(ct);
                var stream = _client.GetStream();
                _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
                var reader = new StreamReader(stream, Encoding.UTF8);
                await ReadLoopAsync(reader, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // остановка сервера по запросу — ожидаемо, не ошибка
        }
    }

    private async Task ReadLoopAsync(StreamReader reader, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            string? line;
            try
            {
                line = await reader.ReadLineAsync(ct);
            }
            catch (IOException)
            {
                break; // устройство оборвало соединение
            }
            if (line is null) break;

            try
            {
                var envelope = JsonSerializer.Deserialize<Envelope>(line);
                if (envelope?.Type == "reading" && envelope.Reading is not null)
                    ReadingReceived?.Invoke(this, envelope.Reading.ToDomain());
            }
            catch (JsonException)
            {
                // повреждённое сообщение — пропускаем, не роняя соединение
            }
        }
    }

    public async Task SendCommandAsync(ActuatorCommand command)
    {
        if (_writer is null) return; // устройство ещё не подключилось — команда не критична
        var envelope = new Envelope { Type = "command", Command = CommandDto.From(command) };
        await _writer.WriteLineAsync(JsonSerializer.Serialize(envelope));
    }

    public Task SendReadingAsync(SensorReading reading) =>
        throw new NotSupportedException("Сервер не отправляет показания — их отправляет устройство.");

    public void Dispose()
    {
        _cts?.Cancel();
        _writer?.Dispose();
        _client?.Dispose();
        _listener?.Stop();
    }
}

// ---------- Клиентская сторона (используется симулятором устройства — роль ESP32) ----------

/// <summary>
/// Клиентская сторона протокола — исполняет роль реального ESP32: подключается
/// к серверу, публикует показания датчиков и принимает команды управления
/// исполнительными механизмами.
/// </summary>
public class TcpDeviceClient : IDataTransport
{
    private readonly string _host;
    private readonly int _port;
    private TcpClient? _client;
    private StreamWriter? _writer;

    public event EventHandler<SensorReading>? ReadingReceived;
    public event EventHandler<ActuatorCommand>? CommandReceived;

    public TcpDeviceClient(string host, int port)
    {
        _host = host;
        _port = port;
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        try
        {
            _client = new TcpClient();
            await _client.ConnectAsync(_host, _port, ct);
            var stream = _client.GetStream();
            _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
            var reader = new StreamReader(stream, Encoding.UTF8);
            _ = ReadLoopAsync(reader, ct);
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            throw new DataTransportException($"Не удалось подключиться к серверу {_host}:{_port}", ex);
        }
    }

    private async Task ReadLoopAsync(StreamReader reader, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            string? line;
            try { line = await reader.ReadLineAsync(ct); }
            catch (IOException) { break; }
            if (line is null) break;

            try
            {
                var envelope = JsonSerializer.Deserialize<Envelope>(line);
                if (envelope?.Type == "command" && envelope.Command is not null)
                    CommandReceived?.Invoke(this, envelope.Command.ToDomain());
            }
            catch (JsonException) { /* игнорируем битые сообщения */ }
        }
    }

    public async Task SendReadingAsync(SensorReading reading)
    {
        if (_writer is null) throw new DataTransportException("Нет соединения с сервером");
        var envelope = new Envelope { Type = "reading", Reading = ReadingDto.From(reading) };
        await _writer.WriteLineAsync(JsonSerializer.Serialize(envelope));
    }

    public Task SendCommandAsync(ActuatorCommand command) =>
        throw new NotSupportedException("Устройство не отправляет команды — их отправляет сервер.");

    public void Dispose()
    {
        _writer?.Dispose();
        _client?.Dispose();
    }
}
