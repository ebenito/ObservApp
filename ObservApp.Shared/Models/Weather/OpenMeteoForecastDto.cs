using System.Text.Json.Serialization;

namespace ObservApp.Shared.Models;

public sealed class OpenMeteoForecastDto
{
	[JsonPropertyName("timezone")]
	public string Timezone { get; set; } = "UTC";

	[JsonPropertyName("hourly")]
	public OpenMeteoHourlyDto Hourly { get; set; } = new();
}

public sealed class OpenMeteoHourlyDto
{
	[JsonPropertyName("time")] public List<string> Time { get; set; } = [];
	[JsonPropertyName("cloud_cover")] public List<int?> CloudCover { get; set; } = [];
	[JsonPropertyName("cloud_cover_low")] public List<int?> CloudCoverLow { get; set; } = [];
	[JsonPropertyName("cloud_cover_mid")] public List<int?> CloudCoverMid { get; set; } = [];
	[JsonPropertyName("cloud_cover_high")] public List<int?> CloudCoverHigh { get; set; } = [];
	[JsonPropertyName("temperature_2m")] public List<double?> Temperature2m { get; set; } = [];
	[JsonPropertyName("relative_humidity_2m")] public List<int?> RelativeHumidity2m { get; set; } = [];
	[JsonPropertyName("dew_point_2m")] public List<double?> DewPoint2m { get; set; } = [];
	[JsonPropertyName("precipitation_probability")] public List<int?> PrecipitationProbability { get; set; } = [];
	[JsonPropertyName("precipitation")] public List<double?> Precipitation { get; set; } = [];
	[JsonPropertyName("visibility")] public List<double?> Visibility { get; set; } = [];
	[JsonPropertyName("wind_speed_10m")] public List<double?> WindSpeed10m { get; set; } = [];
	[JsonPropertyName("wind_gusts_10m")] public List<double?> WindGusts10m { get; set; } = [];
	[JsonPropertyName("wind_speed_300hPa")] public List<double?> WindSpeed300hPa { get; set; } = [];
	[JsonPropertyName("wind_speed_250hPa")] public List<double?> WindSpeed250hPa { get; set; } = [];
	[JsonPropertyName("cape")] public List<double?> Cape { get; set; } = [];
	[JsonPropertyName("lifted_index")] public List<double?> LiftedIndex { get; set; } = [];
}
