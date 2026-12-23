namespace ObservApp.Shared.Models;

public sealed class AstronomyForecastResult
{
	public IReadOnlyList<HourlyAstronomyForecast> Hourly { get; init; } = [];
	public string TimeZoneId { get; init; } = "UTC";
	public DateTime GeneratedAtUtc { get; init; } = DateTime.UtcNow;
	public bool SevenTimerAvailable { get; init; }
	public string? WarningCode { get; init; }
	public string? ErrorCode { get; init; }
}
