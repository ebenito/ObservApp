namespace ObservApp.Shared.Models;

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

	public int SeeingIndex { get; init; }
	public int TransparencyIndex { get; init; }
	public int AstronomyQualityScore { get; init; }

	public bool IsSevenTimerFallback { get; init; }
}
