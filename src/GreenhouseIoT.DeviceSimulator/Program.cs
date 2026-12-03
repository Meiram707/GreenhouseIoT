using GreenhouseIoT.Core.Devices;
using GreenhouseIoT.Core.Simulation;
using GreenhouseIoT.Core.Transport;
using GreenhouseIoT.Domain;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("=== GreenhouseIoT — симулятор устройства (роль ESP32) ===");
Console.WriteLine("Запустите GreenhouseIoT.App ПЕРЕД этим симулятором — он поднимает сервер на порту 5050.\n");

var env = new GreenhouseEnvironmentModel();
const string deviceId = "esp32-greenhouse-01";

var sensors = new List<ISensor>
{
    new TemperatureSensor(deviceId, env),
    new HumiditySensor(deviceId, env),
    new SoilMoistureSensor(deviceId, env),
    new LightSensor(deviceId, env),
};

var actuators = new Dictionary<ActuatorType, IActuator>
{
    [ActuatorType.Fan] = new FanActuator(env),
    [ActuatorType.WaterPump] = new WaterPumpActuator(env),
    [ActuatorType.Heater] = new HeaterActuator(env),
    [ActuatorType.GrowLight] = new GrowLightActuator(env),
};

using var transport = new TcpDeviceClient("127.0.0.1", 5050);
transport.CommandReceived += (_, cmd) =>
{
    if (!actuators.TryGetValue(cmd.Actuator, out var actuator)) return;
    if (cmd.TurnOn) actuator.TurnOn(); else actuator.TurnOff();
    Console.WriteLine($"  <- команда от сервера: {cmd}");
};

while (true)
{
    try
    {
        await transport.StartAsync();
        Console.WriteLine("Подключено к серверу. Передача показаний каждую секунду, Ctrl+C для выхода.\n");
        break;
    }
    catch (DataTransportException)
    {
        Console.WriteLine("Сервер недоступен, повтор через 3 секунды...");
        await Task.Delay(3000);
    }
}

while (true)
{
    env.Tick();
    foreach (var sensor in sensors)
    {
        try
        {
            var reading = sensor.Read();
            await transport.SendReadingAsync(reading);
            Console.WriteLine($"  -> {reading}");
        }
        catch (SensorOutOfRangeException ex)
        {
            Console.WriteLine($"  !! {ex.Message}");
        }
    }
    await Task.Delay(1000);
}
