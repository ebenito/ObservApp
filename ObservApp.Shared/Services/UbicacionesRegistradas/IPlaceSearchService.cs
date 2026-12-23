namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

public interface IPlaceSearchService
{
	string? LastError { get; }

	Task<IReadOnlyList<PlaceSearchResult>> SearchAsync(
		string query,
		CancellationToken cancellationToken = default);

	Task<double?> ResolveAltitudeAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken = default);
}
