namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

public static class AstronomyForecastWindowBuilder
{
	public static List<HourlyAstronomyForecast> Build(
		IReadOnlyList<HourlyAstronomyForecast> hourly,
		DateTime sessionUtc,
		int durationHours = 3)
	{
		var sessionUtcValue = sessionUtc.Kind == DateTimeKind.Utc
			? sessionUtc
			: sessionUtc.ToUniversalTime();
		var windowStartUtc = new DateTime(
			sessionUtcValue.Year,
			sessionUtcValue.Month,
			sessionUtcValue.Day,
			sessionUtcValue.Hour,
			0,
			0,
			DateTimeKind.Utc);

		return hourly
			.Where(item => item.TimeUtc >= windowStartUtc && item.TimeUtc <= windowStartUtc.AddHours(durationHours))
			.OrderBy(item => item.TimeUtc)
			.Take(4)
			.ToList();
	}
}
