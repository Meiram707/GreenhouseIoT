using GreenhouseIoT.Core.Repositories;
using GreenhouseIoT.Domain;
using Xunit;

namespace GreenhouseIoT.Tests;

public class JsonFileRepositoryTests : IDisposable
{
    private readonly string _tempFile = Path.Combine(Path.GetTempPath(), $"repo_{Guid.NewGuid()}.json");

    [Fact]
    public void AddGetUpdateDelete_RoundTripsCorrectly()
    {
        var repo = new JsonFileRepository<ThresholdSetting>(_tempFile);
        var item = new ThresholdSetting(SensorType.Temperature, 10, 20, "исходное правило");
        repo.Add(item);

        var all = repo.GetAll();
        Assert.Single(all);
        Assert.Equal(item.Id, all[0].Id);

        var updated = new ThresholdSetting(item.Id, SensorType.Temperature, 15, 25, "обновлённое правило");
        repo.Update(updated);

        var fetched = repo.GetById(item.Id);
        Assert.NotNull(fetched);
        Assert.Equal(15, fetched!.MinValue);
        Assert.Equal("обновлённое правило", fetched.Description);

        repo.Delete(item.Id);
        Assert.Empty(repo.GetAll());
    }

    public void Dispose()
    {
        if (File.Exists(_tempFile)) File.Delete(_tempFile);
    }
}
