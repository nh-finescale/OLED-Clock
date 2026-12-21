using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace OledStats;

public sealed class SystemStatsCollector
{
    private CpuTimes _previousCpuTimes = ReadCpuTimes();

    public SystemStats Read(OledStatsOptions options)
    {
        var cpuPercent = ReadCpuPercent();

        return new SystemStats(
            GetIpAddress(),
            cpuPercent,
            ReadTemperature(options.TemperaturePath));
    }

    private double ReadCpuPercent()
    {
        var current = ReadCpuTimes();
        var totalDelta = current.Total - _previousCpuTimes.Total;
        var idleDelta = current.Idle - _previousCpuTimes.Idle;
        _previousCpuTimes = current;

        return totalDelta <= 0
            ? 0
            : Math.Clamp((totalDelta - idleDelta) * 100.0 / totalDelta, 0, 100);
    }

    private static CpuTimes ReadCpuTimes()
    {
        var firstLine = File.ReadLines("/proc/stat").FirstOrDefault()
            ?? throw new IOException("Could not read aggregate CPU counters from /proc/stat.");
        var fields = firstLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length < 5 || fields[0] != "cpu")
        {
            throw new IOException("The first line of /proc/stat did not contain aggregate CPU counters.");
        }

        var counters = fields.Skip(1).Select(value =>
            ulong.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture)).ToArray();
        var total = counters.Aggregate(0UL, (sum, value) => checked(sum + value));
        var idle = checked(counters[3] + (counters.Length > 4 ? counters[4] : 0));
        return new CpuTimes(total, idle);
    }

    private static double ReadTemperature(string path)
    {
        if (!File.Exists(path))
        {
            return 0;
        }

        var rawValue = double.Parse(File.ReadAllText(path).Trim(), CultureInfo.InvariantCulture);
        return rawValue > 1000 ? rawValue / 1000 : rawValue;
    }

    private static string GetIpAddress()
    {
        var defaultInterface = GetDefaultRouteInterface();
        if (defaultInterface is not null)
        {
            var address = GetInterfaceAddress(defaultInterface);
            if (address is not null)
            {
                return address.ToString();
            }
        }

        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                networkInterface.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            var address = GetInterfaceAddress(networkInterface.Name);
            if (address is not null)
            {
                return address.ToString();
            }
        }

        return "0.0.0.0";
    }

    private static string? GetDefaultRouteInterface()
    {
        if (!File.Exists("/proc/net/route"))
        {
            return null;
        }

        foreach (var line in File.ReadLines("/proc/net/route").Skip(1))
        {
            var fields = line.Split('\t', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length >= 4 &&
                fields[1] == "00000000" &&
                uint.TryParse(fields[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var flags) &&
                (flags & 1) != 0)
            {
                return fields[0];
            }
        }

        return null;
    }

    private static IPAddress? GetInterfaceAddress(string interfaceName) =>
        NetworkInterface.GetAllNetworkInterfaces()
            .FirstOrDefault(item => item.Name == interfaceName)?
            .GetIPProperties()
            .UnicastAddresses
            .Select(item => item.Address)
            .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork &&
                                       !IPAddress.IsLoopback(address));

    private readonly record struct CpuTimes(ulong Total, ulong Idle);
}
