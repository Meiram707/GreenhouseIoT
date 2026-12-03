using GreenhouseIoT.Domain;
using Xunit;

namespace GreenhouseIoT.Tests;

public class ThresholdSettingTests
{
    [Fact]
    public void Constructor_Throws_WhenMinIsNotLessThanMax()
    {
        Assert.Throws<ArgumentException>(() => new ThresholdSetting(SensorType.Temperature, 30, 20, "bad"));
    }

    [Theory]
    [InlineData(25, true)]
    [InlineData(5, false)]
    [InlineData(40, false)]
    public void IsWithinRange_ReturnsExpected(double value, bool expected)
    {
        var threshold = new ThresholdSetting(SensorType.Temperature, 10, 30, "test");
        Assert.Equal(expected, threshold.IsWithinRange(value));
    }
}

public class SensorTests
{
    private class FakeSensor : SensorBase
    {
        private readonly double _value;
        public FakeSensor(double value) : base("fake-device", SensorType.Temperature, "°C") => _value = value;
        protected override double GetRawValue() => _value;
        protected override (double Min, double Max) PhysicalLimits => (-20, 80);
    }

    [Fact]
    public void Read_ReturnsReading_WhenValueWithinPhysicalLimits()
    {
        var sensor = new FakeSensor(25);
        var reading = sensor.Read();
        Assert.Equal(25, reading.Value);
    }

    [Fact]
    public void Read_Throws_WhenValueOutsidePhysicalLimits()
    {
        var sensor = new FakeSensor(999);
        Assert.Throws<SensorOutOfRangeException>(() => sensor.Read());
    }
}
