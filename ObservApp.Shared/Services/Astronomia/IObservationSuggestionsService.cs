namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

public interface IObservationSuggestionsService
{
	Task<IReadOnlyList<ObservationTargetSuggestion>> GetSuggestionsAsync(
		DateTime localStart,
		double latitude,
		double longitude,
		double altitudeMeters,
		CancellationToken cancellationToken = default);
}
