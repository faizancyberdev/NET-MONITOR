namespace NetMonitor;

public static class UnitHelper
{
    public static (string down, string up) Format(bool bits, long downBytes, long upBytes)
    {
        return (FormatSpeed(bits, downBytes), FormatSpeed(bits, upBytes));
    }

    public static string FormatSpeed(bool bits, long bytesPerSec)
    {
        double value = bytesPerSec;
        string unit;

        if (bits)
        {
            value *= 8;
            if (value >= 1_000_000_000) { value /= 1_000_000_000; unit = "Gbps"; }
            else if (value >= 1_000_000) { value /= 1_000_000; unit = "Mbps"; }
            else if (value >= 1_000) { value /= 1_000; unit = "Kbps"; }
            else unit = "bps";
        }
        else
        {
            if (value >= 1_000_000_000) { value /= 1_000_000_000; unit = "GB/s"; }
            else if (value >= 1_000_000) { value /= 1_000_000; unit = "MB/s"; }
            else if (value >= 1_000) { value /= 1_000; unit = "KB/s"; }
            else unit = "B/s";
        }

        value = Math.Round(value, value >= 100 ? 0 : value >= 10 ? 1 : 2);
        return $"{value} {unit}";
    }
}
