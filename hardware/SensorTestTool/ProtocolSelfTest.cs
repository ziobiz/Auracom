using System.Text;

namespace AuraSensorTestTool;

internal static class ProtocolSelfTest
{
    public static bool Run()
    {
        var lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "samples", "measure_response_10lines.txt"));
        var sb = new StringBuilder();
        sb.AppendLine("Rff");
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            sb.AppendLine(line.Trim());
        }
        sb.AppendLine(AuraComSensorProtocol.EndBanner);

        var result = AuraComSensorProtocol.ParseFromLog(sb.ToString());
        if (!result.Success || result.Samples.Count != 10)
            return false;
        if (result.AData.Length != 50)
            return false;
        return result.Samples.All(s => s.ChecksumOk);
    }
}
