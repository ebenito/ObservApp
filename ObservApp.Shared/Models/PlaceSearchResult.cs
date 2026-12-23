namespace ObservApp.Shared.Models;

public sealed class PlaceSearchResult
{
	public string DisplayName { get; init; } = string.Empty;

	public string ShortName { get; init; } = string.Empty;

	public double Latitude { get; init; }

	public double Longitude { get; init; }
}
