namespace riglink.Models;

public record SensorReading(
    string Name,
    string Units,
    double? Value,
    double? Max,
    uint Gpu,
    int SrcId
);
