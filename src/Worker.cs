using Microsoft.Extensions.Options;

namespace OledStats;

public sealed class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly OledStatsOptions _options;
    private readonly SystemStatsCollector _statsCollector;
    private readonly FastClockClient _fastClockClient;

    public Worker(
        ILogger<Worker> logger,
        IOptions<OledStatsOptions> options,
        SystemStatsCollector statsCollector,
        FastClockClient fastClockClient)
    {
        _logger = logger;
        _options = options.Value;
        _statsCollector = statsCollector;
        _fastClockClient = fastClockClient;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _options.Validate();

        using var display = new Ssd1306Display(_options.I2cDevice, _options.I2cAddress);
        display.Initialize();
        _logger.LogInformation("OLED stats service started on {I2cDevice} at address 0x{I2cAddress:X2}",
            _options.I2cDevice, _options.I2cAddress);

        byte[]? lastFrame = null;
        try
        {
            var nextStatsRead = DateTimeOffset.MinValue;
            var nextClockRead = DateTimeOffset.MinValue;
            SystemStats? stats = null;
            ClockStatus? clockStatus = null;

            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTimeOffset.UtcNow;
                if (now >= nextStatsRead)
                {
                    stats = _statsCollector.Read(_options);
                    nextStatsRead = now.AddSeconds(_options.RefreshIntervalSeconds);
                }

                if (now >= nextClockRead)
                {
                    clockStatus = await _fastClockClient.GetStatusAsync(stoppingToken);
                    nextClockRead = DateTimeOffset.UtcNow.AddSeconds(_options.FastClock.PollIntervalSeconds);
                }

                if (stats is not null)
                {
                    var frame = OledFrameRenderer.Render(
                        stats, clockStatus, _options.FastClock.ClockName, _options.Rotation);
                    if (lastFrame is null || !frame.AsSpan().SequenceEqual(lastFrame))
                    {
                        display.Show(frame);
                        lastFrame = frame;
                    }
                }

                var nextUpdate = nextStatsRead < nextClockRead ? nextStatsRead : nextClockRead;
                var delay = nextUpdate - DateTimeOffset.UtcNow;
                await Task.Delay(delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(50), stoppingToken);
            }
        }
        finally
        {
            display.Clear();
        }
    }
}
