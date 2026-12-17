using Microsoft.Extensions.Options;
using riglink.Models;
using riglink.Options;

namespace riglink.Services;

public class SnapshotService
{
    private readonly ISensorSource _source;
    private readonly DashboardOptions _dash;
    private readonly ILogger<SnapshotService> _log;

    public SnapshotService(ISensorSource source, IOptionsSnapshot<DashboardOptions> dash,
        ILogger<SnapshotService> log)
    {
        _source = source;
        _dash = dash.Value;
        _log = log;
    }

    public Task<DashboardSnapshot> GetAsync(CancellationToken ct)
    {
        try
        {
            var sensors = _source.Read();
            double totalRamMb =
                GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0;

            return Task.FromResult(
                SnapshotMapper.Build(sensors, _dash.GpuNumber, totalRamMb));
        }
        catch (FileNotFoundException)
        {
            _log.LogWarning("MSI Afterburner shared memory not found");
            return Task.FromResult(DashboardSnapshot.Offline("afterburner_not_running"));
        }
        catch (InvalidDataException ex)
        {
            _log.LogWarning("Invalid shared memory: {Message}", ex.Message);
            return Task.FromResult(DashboardSnapshot.Offline("invalid_data"));
        }
        catch (StaleDataException)
        {
            _log.LogWarning("MSI Afterburner stopped updating");
            return Task.FromResult(DashboardSnapshot.Offline("afterburner_stale"));
        }
    }
}