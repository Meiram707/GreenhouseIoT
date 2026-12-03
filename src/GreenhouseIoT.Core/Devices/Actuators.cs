using GreenhouseIoT.Core.Simulation;
using GreenhouseIoT.Domain;

namespace GreenhouseIoT.Core.Devices;

public class FanActuator : ActuatorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public FanActuator(GreenhouseEnvironmentModel env) : base(ActuatorType.Fan) => _env = env;
    protected override void OnActivate() => _env.FanOn = true;
    protected override void OnDeactivate() => _env.FanOn = false;
}

public class WaterPumpActuator : ActuatorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public WaterPumpActuator(GreenhouseEnvironmentModel env) : base(ActuatorType.WaterPump) => _env = env;
    protected override void OnActivate() => _env.PumpOn = true;
    protected override void OnDeactivate() => _env.PumpOn = false;
}

public class HeaterActuator : ActuatorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public HeaterActuator(GreenhouseEnvironmentModel env) : base(ActuatorType.Heater) => _env = env;
    protected override void OnActivate() => _env.HeaterOn = true;
    protected override void OnDeactivate() => _env.HeaterOn = false;
}

public class GrowLightActuator : ActuatorBase
{
    private readonly GreenhouseEnvironmentModel _env;
    public GrowLightActuator(GreenhouseEnvironmentModel env) : base(ActuatorType.GrowLight) => _env = env;
    protected override void OnActivate() => _env.GrowLightOn = true;
    protected override void OnDeactivate() => _env.GrowLightOn = false;
}
