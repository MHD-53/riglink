namespace riglink.Models;

public record Metric(double? Value, string Unit, double? Max);

public record GpuInfo(
    Metric? Temperature, Metric? Usage, Metric? CoreClock,
    Metric? MemoryClock, Metric? Power, Metric? VramUsed,
    Metric? FanSpeed);

public record CpuInfo(
    Metric? Temperature, Metric? Usage, Metric? Clock, Metric? Power);

public record DashboardSnapshot(
    bool Connected,
    DateTime? UpdatedAt,
    GpuInfo? Gpu,
    CpuInfo? Cpu,
    Metric? RamUsed,
    Metric? Fps,
    Metric? Fps1Low,
    string? Error = null)
{
    public static DashboardSnapshot Offline(string error) =>
        new(false, null, null, null, null, null, null, error);
}