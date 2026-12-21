namespace OledStats;

public sealed class FastClockOptions
{
    public string ServerAddress { get; set; } = "127.0.0.1";
    public int ServerPort { get; set; } = 5000;
    public string ClockName { get; set; } = "Demo";
    public int PollIntervalSeconds { get; set; } = 2;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ServerAddress) ||
            ServerAddress.Contains("://", StringComparison.Ordinal) ||
            Uri.CheckHostName(ServerAddress) == UriHostNameType.Unknown)
        {
            throw new InvalidOperationException(
                "OledStats:FastClock:ServerAddress must be a hostname or IP address without a scheme.");
        }

        if (ServerPort is < 1 or > 65535)
        {
            throw new InvalidOperationException("OledStats:FastClock:ServerPort must be between 1 and 65535.");
        }

        if (string.IsNullOrWhiteSpace(ClockName))
        {
            throw new InvalidOperationException("OledStats:FastClock:ClockName must not be empty.");
        }

        if (PollIntervalSeconds < 1)
        {
            throw new InvalidOperationException("OledStats:FastClock:PollIntervalSeconds must be at least 1.");
        }
    }

    public Uri CreateBaseUri() =>
        new UriBuilder(Uri.UriSchemeHttp, ServerAddress, ServerPort).Uri;
}
