namespace OledStats;

public sealed class OledStatsOptions
{
    public string I2cDevice { get; set; } = "/dev/i2c-1";
    public int I2cAddress { get; set; } = 0x3C;
    public int Rotation { get; set; } = 1;
    public int RefreshIntervalSeconds { get; set; } = 5;
    public string TemperaturePath { get; set; } = "/sys/class/thermal/thermal_zone0/temp";
    public FastClockOptions FastClock { get; set; } = new();

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(I2cDevice) || !Path.IsPathFullyQualified(I2cDevice))
        {
            throw new InvalidOperationException("OledStats:I2cDevice must be an absolute device path.");
        }

        if (I2cAddress is < 0x03 or > 0x77)
        {
            throw new InvalidOperationException("OledStats:I2cAddress must be a valid 7-bit I2C address.");
        }

        if (Rotation is not (1 or 2))
        {
            throw new InvalidOperationException("OledStats:Rotation must be 1 (normal) or 2 (180 degrees).");
        }

        if (RefreshIntervalSeconds < 1)
        {
            throw new InvalidOperationException("OledStats:RefreshIntervalSeconds must be at least 1.");
        }

        if (string.IsNullOrWhiteSpace(TemperaturePath) || !Path.IsPathFullyQualified(TemperaturePath))
        {
            throw new InvalidOperationException("OledStats:TemperaturePath must be an absolute path.");
        }

        FastClock.Validate();
    }
}
