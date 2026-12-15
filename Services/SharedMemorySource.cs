using System.IO.MemoryMappedFiles;
using System.Text;
using riglink.Models;

namespace riglink.Services;

public class SharedMemorySource : ISensorSource
{
    private const string MapName = "MAHMSharedMemory";
    private const uint ExpectedSignature = 0x4D41484D; // "MAHM"
    private const int MaxAgeSeconds = 10;

    public List<SensorReading> Read()
    {
        // نفتحها عند كل قراءة: رخيص جداً، ويتعامل تلقائياً
        // مع إغلاق Afterburner وإعادة تشغيله
        using var mmf = MemoryMappedFile.OpenExisting(
            MapName, MemoryMappedFileRights.Read);
        using var view = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);

        if (view.ReadUInt32(0) != ExpectedSignature)
            throw new InvalidDataException("Bad MAHM signature");

        uint stamp = view.ReadUInt32(20);
        long age = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - stamp;
        if (age > MaxAgeSeconds)
            throw new StaleDataException();

        uint headerSize = view.ReadUInt32(8);
        uint numEntries = view.ReadUInt32(12);
        uint entrySize = view.ReadUInt32(16);

        var list = new List<SensorReading>((int)numEntries);

        for (int i = 0; i < numEntries; i++)
        {
            long o = headerSize + i * (long)entrySize;

            list.Add(new SensorReading(
                Name: ReadString(view, o, 260),
                Units: ReadString(view, o + 260, 260),
                Value: ToDouble(view.ReadSingle(o + 1300)),
                Max: ToDouble(view.ReadSingle(o + 1308)),
                Gpu: view.ReadUInt32(o + 1316),
                SrcId: (int)view.ReadUInt32(o + 1320)));
        }

        return list;
    }

    // نفس فكرة المحلل القديم: القيم الضخمة أو غير الرقمية تعني "لا بيانات"
    private static double? ToDouble(float f) =>
        float.IsFinite(f) && Math.Abs(f) < 1e30f
            ? Math.Round((double)f, 2)
            : null;

    private static string ReadString(MemoryMappedViewAccessor view, long offset, int max)
    {
        var bytes = new byte[max];
        view.ReadArray(offset, bytes, 0, max);

        int end = Array.IndexOf(bytes, (byte)0);
        if (end < 0) end = max;

        return Encoding.Latin1.GetString(bytes, 0, end);
    }
}

public class StaleDataException : Exception { }