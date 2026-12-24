namespace ObservApp.Shared.Models;

public enum AstronomyMetricSource
{
	Unavailable,
	SevenTimer,
	OpenMeteo
}

public sealed class HourlyAstronomyForecast
{
	public DateTime TimeUtc { get; init; }

	public int CloudCoverTotal { get; init; }
	public int CloudCoverLow { get; init; }
	public int CloudCoverMid { get; init; }
	public int CloudCoverHigh { get; init; }

	public double Temperature { get; init; }
	public double DewPoint { get; init; }
	public int RelativeHumidity { get; init; }
	public bool HasDewRisk => (Temperature - DewPoint) <= 2.0;

	public double PrecipitationMm { get; init; }
	public int PrecipitationProbability { get; init; }

	public double WindSpeedKmh { get; init; }
	public double WindGustsKmh { get; init; }

	public double JetStreamSpeedMs { get; init; }
	public bool HasJetStreamAlert => JetStreamSpeedMs > 25.0;

	public int? SevenTimerSeeingScale { get; init; }
	public int? SevenTimerTransparencyScale { get; init; }
	public int? SevenTimerLiftedIndex { get; init; }
	public string? SeeingArcsecRange { get; init; }
	public string? TransparencyExtinctionRange { get; init; }
	public int SeeingIndex { get; init; }
	public int TransparencyIndex { get; init; }
	public AstronomyMetricSource SeeingSource { get; init; } = AstronomyMetricSource.Unavailable;
	public AstronomyMetricSource TransparencySource { get; init; } = AstronomyMetricSource.Unavailable;
	public bool HasSeeingData => SeeingIndex > 0;
	public bool HasTransparencyData => TransparencyIndex > 0;
	public bool HasSevenTimerData => SeeingSource == AstronomyMetricSource.SevenTimer || TransparencySource == AstronomyMetricSource.SevenTimer;
	public bool? IsPlanetarySeeingSuitable => HasSeeingData
		? SeeingSource == AstronomyMetricSource.SevenTimer
			? SevenTimerSeeingScale.HasValue && SevenTimerSeeingScale.Value <= 3
			: SeeingIndex >= 4
		: null;
	public bool? IsDeepSkyTransparencySuitable => HasTransparencyData
		? TransparencySource == AstronomyMetricSource.SevenTimer
			? SevenTimerTransparencyScale.HasValue && SevenTimerTransparencyScale.Value <= 2
			: TransparencyIndex >= 4
		: null;
	public int AstronomyQualityScore { get; init; }

	public bool IsSevenTimerFallback { get; init; }
}
