using riglink.Models;

namespace riglink.Services;

public static class SnapshotMapper
{
    public static DashboardSnapshot Build(
        List<SensorReading> sensors, int gpuNumber, double totalRamMb)
    {
        uint g = (uint)(gpuNumber - 1);

        // أرقام أنواع حساسات كرت الشاشة
        int[] gpuIds = { 0, 32, 34, 48, 49, 97 };
        var gpuSensors = sensors.Where(s => gpuIds.Contains(s.SrcId)).ToList();

        // إن لم يكن الكرت المختار موجوداً، خذ أول كرت متاح
        if (gpuSensors.Count > 0 && !gpuSensors.Any(s => s.Gpu == g))
            g = gpuSensors.Min(s => s.Gpu);

        var gpu = new GpuInfo(
            Temperature: Find(sensors, 0, g),
            Usage: Find(sensors, 48, g),
            CoreClock: Find(sensors, 32, g),
            MemoryClock: Find(sensors, 34, g),
            Power: Find(sensors, 97, g),
            VramUsed: Find(sensors, 49, g),
            FanSpeed: Find(sensors, 16, g));

        var cpu = new CpuInfo(
            Temperature: Find(sensors, 128),
            Usage: Find(sensors, 144),
            Clock: Find(sensors, 160),
            Power: Find(sensors, 256));

        var ram = Find(sensors, 145);
        if (ram is not null)
            ram = ram with { Max = totalRamMb };

        return new DashboardSnapshot(
            Connected: true,
            UpdatedAt: DateTime.UtcNow,
            Gpu: gpu,
            Cpu: cpu,
            RamUsed: ram,
            Fps: NullIfZero(Find(sensors, 80)),
            Fps1Low: NullIfZero(Find(sensors, 85)));
    }

    private static Metric? Find(List<SensorReading> all, int srcId, uint? gpu = null)
    {
        var s = all.FirstOrDefault(x =>
            x.SrcId == srcId && (gpu is null || x.Gpu == gpu));

        return s is null ? null : new Metric(s.Value, s.Units, s.Max);
    }

    // FPS = 0 يعني أنه لا توجد لعبة، فنعتبره "لا بيانات"
    private static Metric? NullIfZero(Metric? m) =>
        m is not null && m.Value == 0 ? m with { Value = null } : m;
}