using System.Globalization;
using System.Xml.Linq;
using riglink.Models;

namespace riglink.Services;

public static class MsiXmlParser
{
    public static List<SensorReading> Parse(string xml)
    {
        var doc = XDocument.Parse(xml);

        return doc.Descendants("HardwareMonitorEntry")
            .Select(e => new SensorReading(
                Name: (string?)e.Element("srcName") ?? "",
                Units: (string?)e.Element("srcUnits") ?? "",
                Value: ToDouble(e.Element("data")),
                Max: ToDouble(e.Element("maxLimit")),
                Gpu: ToUInt(e.Element("gpu")),
                SrcId: ToInt(e.Element("srcId"))))
            .ToList();
    }

    private static double? ToDouble(XElement? el)
    {
        if (el is null) return null;

        var ok = double.TryParse(el.Value, NumberStyles.Float,
            CultureInfo.InvariantCulture, out var v);

        // رفض ما ليس رقماً أو القيم الضخمة جداً (احتياط لقيم "لا بيانات")
        return ok && double.IsFinite(v) && Math.Abs(v) < 1e30 ? v : null;
    }

    private static uint ToUInt(XElement? el) =>
        uint.TryParse(el?.Value, out var v) ? v : uint.MaxValue;

    private static int ToInt(XElement? el) =>
        int.TryParse(el?.Value, out var v) ? v : -1;
}