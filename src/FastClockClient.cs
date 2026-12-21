using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace OledStats;

public sealed class FastClockClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FastClockClient> _logger;
    private readonly FastClockOptions _options;
    private readonly Uri _baseUri;

    public FastClockClient(
        HttpClient httpClient,
        IOptions<FastClockOptions> options,
        ILogger<FastClockClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options.Value;
        _baseUri = _options.CreateBaseUri();
    }

    public async Task<ClockStatus?> GetStatusAsync(CancellationToken cancellationToken)
    {
        var uri = new Uri(_baseUri,
            $"api/clocks/{Uri.EscapeDataString(_options.ClockName)}/time");

        try
        {
            using var response = await _httpClient.GetAsync(uri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "FastClock API returned HTTP {StatusCode} for clock {ClockName} at {RequestUri}",
                    (int)response.StatusCode, _options.ClockName, uri);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<ClockTimeResponse>(
                cancellationToken: cancellationToken);
            if (result is null ||
                !TimeOnly.TryParseExact(result.Time, "HH:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var time) ||
                result.IsRunning is null)
            {
                _logger.LogWarning(
                    "FastClock API returned an invalid time/status payload for clock {ClockName} at {RequestUri}",
                    _options.ClockName, uri);
                return null;
            }

            return new ClockStatus(
                time.ToString("HH:mm", CultureInfo.InvariantCulture),
                result.IsRunning.Value,
                result.StoppingReason);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Could not retrieve FastClock status for clock {ClockName} from {RequestUri}",
                _options.ClockName, uri);
            return null;
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "FastClock returned invalid JSON for clock {ClockName} from {RequestUri}",
                _options.ClockName, uri);
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("FastClock request timed out for clock {ClockName} at {RequestUri}",
                _options.ClockName, uri);
            return null;
        }
    }

    private sealed class ClockTimeResponse
    {
        [JsonPropertyName("time")]
        public string? Time { get; init; }

        [JsonPropertyName("isRunning")]
        public bool? IsRunning { get; init; }

        [JsonPropertyName("stoppingReason")]
        public string? StoppingReason { get; init; }
    }
}

public sealed record ClockStatus(string Time, bool IsRunning, string? StoppingReason);
