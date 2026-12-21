namespace OledStats;

public sealed record SystemStats(
    string IpAddress,
    double CpuPercent,
    double TemperatureCelsius);
