using GreenhouseIoT.Core.Simulation;
using GreenhouseIoT.Domain;

namespace GreenhouseIoT.Core.Devices;

public class TemperatureSensor : SensorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public TemperatureSensor(string deviceId, GreenhouseEnvironmentModel env) : base(deviceId, SensorType.Temperature, "°C") => _env = env;
    protected override double GetRawValue() => _env.Temperature;
    protected override (double Min, double Max) PhysicalLimits => (-20, 80);
}

public class HumiditySensor : SensorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public HumiditySensor(string deviceId, GreenhouseEnvironmentModel env) : base(deviceId, SensorType.Humidity, "%") => _env = env;
    protected override double GetRawValue() => _env.Humidity;
    protected override (double Min, double Max) PhysicalLimits => (0, 100);
}

public class SoilMoistureSensor : SensorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public SoilMoistureSensor(string deviceId, GreenhouseEnvironmentModel env) : base(deviceId, SensorType.SoilMoisture, "%") => _env = env;
    protected override double GetRawValue() => _env.SoilMoisture;
    protected override (double Min, double Max) PhysicalLimits => (0, 100);
}

public class LightSensor : SensorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public LightSensor(string deviceId, GreenhouseEnvironmentModel env) : base(deviceId, SensorType.Light, "lx") => _env = env;
    protected override double GetRawValue() => _env.Light;
    protected override (double Min, double Max) PhysicalLimits => (0, 5000);
}
