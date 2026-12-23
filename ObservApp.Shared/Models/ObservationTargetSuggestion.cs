namespace ObservApp.Shared.Models;

public sealed class ObservationTargetSuggestion
{
	public string Name { get; init; } = string.Empty;

	public TargetType TargetType { get; init; }

	public string Constellation { get; init; } = string.Empty;
}
