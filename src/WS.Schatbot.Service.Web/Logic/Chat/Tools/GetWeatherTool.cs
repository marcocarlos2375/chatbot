using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

/// <summary>
/// Looks up the current weather using the Open-Meteo public API. No API key required.
/// Geocoding: https://geocoding-api.open-meteo.com/v1/search?name=Berlin
/// Forecast:  https://api.open-meteo.com/v1/forecast?latitude=..&longitude=..&current=...
/// </summary>
public class GetWeatherTool : IChatTool
{
    private const string GeocodingBase = "https://geocoding-api.open-meteo.com/v1";
    private const string ForecastBase = "https://api.open-meteo.com/v1";
    private static readonly TimeSpan PerCallTimeout = TimeSpan.FromSeconds(10);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GetWeatherTool> _logger;

    public GetWeatherTool(IHttpClientFactory httpClientFactory, ILogger<GetWeatherTool> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "get_weather";

    public string Description =>
        "Returns the current weather conditions (temperature, wind, sky condition) for a given location. Call this whenever the user asks about the weather, temperature, or sky conditions. Powered by the Open-Meteo public API.";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "location": {
              "type": "string",
              "description": "City or place name (e.g. 'Berlin', 'New York', 'Wallstabe-Schneider HQ')."
            }
          },
          "required": ["location"],
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        var location = args.ValueKind == JsonValueKind.Object &&
                       args.TryGetProperty("location", out var l) && l.ValueKind == JsonValueKind.String
            ? l.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(location))
            return Fail("A location is required.");

        using var perCall = CancellationTokenSource.CreateLinkedTokenSource(ct);
        perCall.CancelAfter(PerCallTimeout);

        var client = _httpClientFactory.CreateClient();

        // 1. Geocode the location.
        GeocodingHit? place;
        try
        {
            var geoUrl = $"{GeocodingBase}/search?name={Uri.EscapeDataString(location)}&count=1&language=en&format=json";
            var geo = await client.GetFromJsonAsync<GeocodingResponse>(geoUrl, perCall.Token);
            place = geo?.Results?.FirstOrDefault();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Geocoding failed for {Location}", location);
            return Fail("Could not look up that location.");
        }

        if (place is null)
            return Fail($"Couldn't find a place named \"{location}\".");

        // 2. Fetch the current weather.
        ForecastResponse? forecast;
        try
        {
            var forecastUrl = $"{ForecastBase}/forecast?latitude={place.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}" +
                              $"&longitude={place.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)}" +
                              "&current=temperature_2m,relative_humidity_2m,wind_speed_10m,weather_code" +
                              "&temperature_unit=celsius&wind_speed_unit=kmh&timezone=auto";
            forecast = await client.GetFromJsonAsync<ForecastResponse>(forecastUrl, perCall.Token);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Forecast fetch failed for {Location} ({Lat}, {Lon})", location, place.Latitude, place.Longitude);
            return Fail("Could not fetch the current weather.");
        }

        if (forecast?.Current is null)
            return Fail("Weather data is unavailable right now.");

        var condition = DescribeWeatherCode(forecast.Current.WeatherCode);
        var prettyPlace = string.IsNullOrEmpty(place.Country) ? place.Name : $"{place.Name}, {place.Country}";

        var modelMessage = JsonSerializer.Serialize(new
        {
            ok = true,
            location = prettyPlace,
            temperatureC = forecast.Current.Temperature,
            humidityPercent = forecast.Current.Humidity,
            windKph = forecast.Current.WindSpeed,
            condition,
            weatherCode = forecast.Current.WeatherCode,
            observedAt = forecast.Current.Time
        });

        var uiSummary = $"Weather in {prettyPlace}: {condition}, {forecast.Current.Temperature:0.#}°C";

        var uiPayload = new
        {
            location = prettyPlace,
            temperatureC = forecast.Current.Temperature,
            humidityPercent = forecast.Current.Humidity,
            windKph = forecast.Current.WindSpeed,
            condition,
            weatherCode = forecast.Current.WeatherCode,
            observedAt = forecast.Current.Time
        };

        return new ChatToolResult(modelMessage, uiSummary, uiPayload);
    }

    private static ChatToolResult Fail(string error) => new(
        ModelMessage: JsonSerializer.Serialize(new { ok = false, error }),
        UiSummary: error);

    // WMO weather interpretation codes — https://open-meteo.com/en/docs
    private static string DescribeWeatherCode(int code) => code switch
    {
        0 => "Clear sky",
        1 => "Mainly clear",
        2 => "Partly cloudy",
        3 => "Overcast",
        45 or 48 => "Fog",
        51 or 53 or 55 => "Drizzle",
        56 or 57 => "Freezing drizzle",
        61 => "Light rain",
        63 => "Moderate rain",
        65 => "Heavy rain",
        66 or 67 => "Freezing rain",
        71 => "Light snow",
        73 => "Moderate snow",
        75 => "Heavy snow",
        77 => "Snow grains",
        80 or 81 or 82 => "Rain showers",
        85 or 86 => "Snow showers",
        95 => "Thunderstorm",
        96 or 99 => "Thunderstorm with hail",
        _ => $"Weather code {code}"
    };

    // --- Open-Meteo response DTOs ---

    private sealed class GeocodingResponse
    {
        [JsonPropertyName("results")] public List<GeocodingHit>? Results { get; set; }
    }

    private sealed class GeocodingHit
    {
        [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;
        [JsonPropertyName("country")] public string? Country { get; set; }
        [JsonPropertyName("latitude")] public double Latitude { get; set; }
        [JsonPropertyName("longitude")] public double Longitude { get; set; }
    }

    private sealed class ForecastResponse
    {
        [JsonPropertyName("current")] public CurrentWeather? Current { get; set; }
    }

    private sealed class CurrentWeather
    {
        [JsonPropertyName("time")] public string Time { get; set; } = string.Empty;
        [JsonPropertyName("temperature_2m")] public double Temperature { get; set; }
        [JsonPropertyName("relative_humidity_2m")] public int Humidity { get; set; }
        [JsonPropertyName("wind_speed_10m")] public double WindSpeed { get; set; }
        [JsonPropertyName("weather_code")] public int WeatherCode { get; set; }
    }
}
