using GreenhouseIoT.Core.Repositories;
using GreenhouseIoT.Core.Services;
using GreenhouseIoT.Core.Strategies;
using GreenhouseIoT.Domain;
using Xunit;

namespace GreenhouseIoT.Tests;

public class DecisionEngineTests : IDisposable
{
    private readonly string _tempFile = Path.Combine(Path.GetTempPath(), $"thresholds_{Guid.NewGuid()}.json");

    [Fact]
    public void BelowMinStrategy_TurnsOnPump_WhenSoilIsDry()
    {
        var repo = new JsonFileRepository<ThresholdSetting>(_tempFile);
        repo.Add(new ThresholdSetting(SensorType.SoilMoisture, 30, 70, "test"));

        var strategies = new List<IControlStrategy>
        {
            new BelowMinStrategy(SensorType.SoilMoisture, ActuatorType.WaterPump, "dry soil"),
        };
        var engine = new DecisionEngine(repo, strategies);

        ActuatorCommand? issued = null;
        engine.CommandIssued += (_, cmd) => issued = cmd;

        var reading = new SensorReading("device-1", SensorType.SoilMoisture, 20, "%");
        engine.Process(reading);

        Assert.NotNull(issued);
        Assert.Equal(ActuatorType.WaterPump, issued!.Actuator);
        Assert.True(issued.TurnOn);
    }

    [Fact]
    public void BelowMinStrategy_DoesNotTrigger_WhenValueWithinRange()
    {
        var repo = new JsonFileRepository<ThresholdSetting>(_tempFile);
        repo.Add(new ThresholdSetting(SensorType.SoilMoisture, 30, 70, "test"));

        var strategies = new List<IControlStrategy>
        {
            new BelowMinStrategy(SensorType.SoilMoisture, ActuatorType.WaterPump, "dry soil"),
        };
        var engine = new DecisionEngine(repo, strategies);

        ActuatorCommand? issued = null;
        engine.CommandIssued += (_, cmd) => issued = cmd;

        var reading = new SensorReading("device-1", SensorType.SoilMoisture, 35, "%");
        engine.Process(reading);

        Assert.Null(issued);
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile)) File.Delete(_tempFile);
    }
}
