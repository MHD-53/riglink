using riglink.Models;

namespace riglink.Services;

public interface ISensorSource
{
    List<SensorReading> Read();
}