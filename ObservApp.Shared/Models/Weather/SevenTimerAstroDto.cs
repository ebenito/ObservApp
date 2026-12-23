using System.Text.Json.Serialization;

namespace ObservApp.Shared.Models;

public sealed class SevenTimerAstroDto
{
	[JsonPropertyName("init")]
	public string Init { get; set; } = string.Empty;

	[JsonPropertyName("dataseries")]
	public List<SevenTimerPointDto> DataSeries { get; set; } = [];
}

public sealed class SevenTimerPointDto
{
	[JsonPropertyName("timepoint")]
	public int TimePointHours { get; set; }

	[JsonPropertyName("seeing")]
	public int? Seeing { get; set; }

	[JsonPropertyName("transparency")]
	public int? Transparency { get; set; }

	[JsonPropertyName("lifted_index")]
	public int? LiftedIndex { get; set; }
}
