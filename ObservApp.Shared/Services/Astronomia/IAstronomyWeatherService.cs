namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

public interface IAstronomyWeatherService
{
	Task<AstronomyForecastResult> GetForecastAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken = default);
}
