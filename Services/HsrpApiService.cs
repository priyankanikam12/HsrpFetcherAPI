using HsrpFetcher.DTOs;
using System.Text.Json;

namespace HsrpFetcher.Services
{
    public interface IHsrpApiService
    {
        Task<HsrpApiResponse?> FetchOrdersAsync(string? startDate = null);
    }

    public class HsrpApiService : IHsrpApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;
        private readonly ILogger<HsrpApiService> _logger;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public HsrpApiService(HttpClient httpClient, IConfiguration config, ILogger<HsrpApiService> logger)
        {
            _httpClient = httpClient;
            _config = config;
            _logger = logger;
        }

        public async Task<HsrpApiResponse?> FetchOrdersAsync(string? startDate = null)
        {
            var baseUrl = _config["HsrpApi:BaseUrl"];
            var endpoint = _config["HsrpApi:Endpoint"];
            var apiKey = _config["HsrpApi:ApiKey"];

            var url = $"{baseUrl}{endpoint}";
            if (!string.IsNullOrWhiteSpace(startDate))
                url += $"?startDate={startDate}";

            _logger.LogInformation("Calling HSRP API: {Url}", url);

            int maxRetries = _config.GetValue<int>("HsrpApi:MaxRetries", 3);
            int retryDelaySeconds = _config.GetValue<int>("HsrpApi:RetryDelaySeconds", 10);

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    var request = new HttpRequestMessage(HttpMethod.Get, url);
                    request.Headers.Add("X-Api-Key", apiKey);

                    var response = await _httpClient.SendAsync(request);

                    if (!response.IsSuccessStatusCode)
                    {
                        var body = await response.Content.ReadAsStringAsync();
                        _logger.LogError("HSRP API returned {StatusCode}: {Body}", (int)response.StatusCode, body);
                        throw new HttpRequestException($"API error {(int)response.StatusCode}: {body}");
                    }

                    var json = await response.Content.ReadAsStringAsync();
                    _logger.LogInformation("HSRP API response received. Length: {Len} chars", json.Length);
                    _logger.LogInformation("Response preview: {Preview}", json.Substring(0, Math.Min(500, json.Length)));

                    var result = JsonSerializer.Deserialize<HsrpApiResponse>(json, _jsonOptions);
                    _logger.LogInformation("Deserialized record count: {Count}", result?.Records?.Count ?? 0);

                    return result;
                }
                catch (HttpRequestException ex) when (
                    ex.InnerException is System.Net.Sockets.SocketException ||
                    ex.Message.Contains("No such host") ||
                    ex.Message.Contains("host is known") ||
                    ex.Message.Contains("timed out"))
                {
                    _logger.LogWarning(
                        "Attempt {Attempt}/{Max} failed — DNS/network error: {Message}. " +
                        (attempt < maxRetries ? $"Retrying in {retryDelaySeconds}s..." : "No more retries."),
                        attempt, maxRetries, ex.Message);

                    if (attempt < maxRetries)
                        await Task.Delay(TimeSpan.FromSeconds(retryDelaySeconds));
                    else
                        throw; // Bubble up after all retries exhausted
                }
            }

            return null; // Unreachable, but satisfies compiler
        }
    }
}