using System.Net;
using System.Xml;
using Microsoft.Extensions.Options;
using riglink.Models;
using riglink.Options;

namespace riglink.Services;

public class SnapshotService
{
    private readonly MsiClient _msi;
    private readonly DashboardOptions _dash;
    private readonly ILogger<SnapshotService> _log;

    public SnapshotService(MsiClient msi, IOptions<DashboardOptions> dash,
        ILogger<SnapshotService> log)
    {
        _msi = msi;
        _dash = dash.Value;
        _log = log;
    }

    public async Task<DashboardSnapshot> GetAsync(CancellationToken ct)
    {
        try
        {
            var xml = await _msi.GetRawXmlAsync(ct);
            var sensors = MsiXmlParser.Parse(xml);
            double totalRamMb =
                GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024.0 / 1024.0;

            return SnapshotMapper.Build(sensors, _dash.GpuNumber, totalRamMb);
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            _log.LogWarning("MSI rejected the credentials");
            return DashboardSnapshot.Offline("unauthorized");
        }
        catch (HttpRequestException ex)
        {
            _log.LogWarning("MSI unreachable: {Message}", ex.Message);
            return DashboardSnapshot.Offline("unreachable");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            _log.LogWarning("MSI request timed out");
            return DashboardSnapshot.Offline("timeout");
        }
        catch (XmlException ex)
        {
            _log.LogWarning("Invalid XML: {Message}", ex.Message);
            return DashboardSnapshot.Offline("invalid_xml");
        }
    }
}