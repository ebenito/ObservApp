namespace ObservApp.Shared.Services;

using CosineKitty;
using ObservApp.Shared.Models;
using ObservApp.Shared.Models.PageModels;

public sealed class ObservationSuggestionsService : IObservationSuggestionsService
{
	private const int ObservationWindowHours = 3;
	private const int SampleStepMinutes = 15;
	private const int MinVisibleMinutes = 60;
	private const double MinAltitudeDeg = 25.0;
	private const int MaxSuggestions = 10;
	private const int MaxSuggestionsPerType = 4;

	private static readonly IReadOnlyDictionary<Body, string> PlanetNames = new Dictionary<Body, string>
	{
		[Body.Mercury] = "Mercurio",
		[Body.Venus] = "Venus",
		[Body.Mars] = "Marte",
		[Body.Jupiter] = "Júpiter"
	};

	private static readonly HashSet<string> PriorityDsoIds = new(StringComparer.OrdinalIgnoreCase)
	{
		"M42", "M13", "M31", "NGC 457", "NGC 869", "NGC 884", "Beta Cyg", "Zeta UMa"
	};

	private readonly IDsoCatalogProvider _dsoCatalogProvider;

	public ObservationSuggestionsService(IDsoCatalogProvider dsoCatalogProvider)
	{
		_dsoCatalogProvider = dsoCatalogProvider;
	}

	public Task<IReadOnlyList<ObservationTargetSuggestion>> GetSuggestionsAsync(
		DateTime localStart,
		double latitude,
		double longitude,
		double altitudeMeters,
		CancellationToken cancellationToken = default)
	{
		var startUtc = DateTime.SpecifyKind(localStart, DateTimeKind.Local).ToUniversalTime();
		var endUtc = startUtc.AddHours(ObservationWindowHours);
		var observer = new Observer(latitude, longitude, altitudeMeters);

		var suggestions = new List<ObservationTargetSuggestion>();

		var moonVisibility = EvaluateBodyVisibility(
			Body.Moon,
			observer,
			startUtc,
			endUtc,
			minAltitudeDeg: 0,
			minVisibleMinutes: SampleStepMinutes,
			cancellationToken);

		if (moonVisibility.IsVisible)
		{
			suggestions.Add(new ObservationTargetSuggestion
			{
				Name = "Luna",
				TargetType = TargetType.Moon,
				Constellation = string.Empty
			});
		}

		foreach (var planet in PlanetNames)
		{
			var visibility = EvaluateBodyVisibility(
				planet.Key,
				observer,
				startUtc,
				endUtc,
				minAltitudeDeg: MinAltitudeDeg,
				minVisibleMinutes: MinVisibleMinutes,
				cancellationToken);

			if (!visibility.IsVisible)
			{
				continue;
			}

			suggestions.Add(new ObservationTargetSuggestion
			{
				Name = planet.Value,
				TargetType = TargetType.Planet,
				Constellation = string.Empty
			});
		}

		var midpoint = startUtc.AddHours(ObservationWindowHours / 2.0);
		var moonIllumination = Astronomy.Illumination(Body.Moon, new AstroTime(midpoint)).phase_fraction * 100.0;

		var dsoSuggestions = BuildDsoSuggestions(
			observer,
			startUtc,
			endUtc,
			moonIllumination,
			cancellationToken);

		foreach (var dsoSuggestion in dsoSuggestions)
		{
			suggestions.Add(dsoSuggestion);
			if (suggestions.Count >= MaxSuggestions)
			{
				break;
			}
		}

		return Task.FromResult<IReadOnlyList<ObservationTargetSuggestion>>(suggestions.Take(MaxSuggestions).ToList());
	}

	private IReadOnlyList<ObservationTargetSuggestion> BuildDsoSuggestions(
		Observer observer,
		DateTime startUtc,
		DateTime endUtc,
		double moonIllumination,
		CancellationToken cancellationToken)
	{
		var candidates = _dsoCatalogProvider.Catalog
			.Where(item => ShouldConsiderDso(item, moonIllumination))
			.Select(item => new
			{
				Dso = item,
				Visibility = EvaluateDsoVisibility(item, observer, startUtc, endUtc, cancellationToken),
				IsPriority = PriorityDsoIds.Contains(item.Id)
			})
			.Where(item => item.Visibility.IsVisible)
			.OrderByDescending(item => item.IsPriority)
			.ThenBy(item => item.Dso.Magnitude)
			.ThenByDescending(item => item.Visibility.MaxAltitude)
			.ToList();

		var perTypeCounter = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		var result = new List<ObservationTargetSuggestion>();

		foreach (var candidate in candidates)
		{
			var typeKey = NormalizeType(candidate.Dso.Type);
			if (!perTypeCounter.TryGetValue(typeKey, out var currentCount))
			{
				currentCount = 0;
			}

			if (currentCount >= MaxSuggestionsPerType)
			{
				continue;
			}

			perTypeCounter[typeKey] = currentCount + 1;

			result.Add(new ObservationTargetSuggestion
			{
				Name = candidate.Dso.Name,
				Constellation = candidate.Dso.Constellation,
				TargetType = MapTargetType(candidate.Dso.Type)
			});

			if (result.Count >= MaxSuggestions)
			{
				break;
			}
		}

		return result;
	}

	private static TargetType MapTargetType(string dsoType)
	{
		return NormalizeType(dsoType) switch
		{
			"doublestar" => TargetType.DoubleStar,
			_ => TargetType.DeepSkyObject
		};
	}

	private static string NormalizeType(string rawType)
	{
		return rawType.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase)
			.Replace("-", string.Empty, StringComparison.OrdinalIgnoreCase)
			.Trim()
			.ToLowerInvariant();
	}

	private static bool ShouldConsiderDso(DsoEntry dso, double moonIllumination)
	{
		if (PriorityDsoIds.Contains(dso.Id))
		{
			return true;
		}

		var normalizedType = NormalizeType(dso.Type);
		var isDeepSkyLike = normalizedType is "galaxy" or "nebula" or "opencluster" or "globularcluster" or "asterism" or "doublestar";
		if (!isDeepSkyLike)
		{
			return false;
		}

		var magnitudeLimit = moonIllumination > 60 && normalizedType is "galaxy" or "nebula"
			? 6.0
			: 8.0;

		return dso.Magnitude <= magnitudeLimit;
	}

	private static VisibilitySnapshot EvaluateBodyVisibility(
		Body body,
		Observer observer,
		DateTime startUtc,
		DateTime endUtc,
		double minAltitudeDeg,
		int minVisibleMinutes,
		CancellationToken cancellationToken)
	{
		var maxAltitude = double.MinValue;
		var visibleMinutes = 0;

		for (var sampleTime = startUtc; sampleTime <= endUtc; sampleTime = sampleTime.AddMinutes(SampleStepMinutes))
		{
			cancellationToken.ThrowIfCancellationRequested();

			var astroTime = new AstroTime(sampleTime);
			var equator = Astronomy.Equator(body, astroTime, observer, EquatorEpoch.OfDate, Aberration.Corrected);
			var horizon = Astronomy.Horizon(astroTime, observer, equator.ra, equator.dec, Refraction.Normal);

			if (horizon.altitude > maxAltitude)
			{
				maxAltitude = horizon.altitude;
			}

			if (horizon.altitude >= minAltitudeDeg)
			{
				visibleMinutes += SampleStepMinutes;
			}
		}

		return new VisibilitySnapshot(visibleMinutes >= minVisibleMinutes, maxAltitude);
	}

	private static VisibilitySnapshot EvaluateDsoVisibility(
		DsoEntry dso,
		Observer observer,
		DateTime startUtc,
		DateTime endUtc,
		CancellationToken cancellationToken)
	{
		var maxAltitude = double.MinValue;
		var visibleMinutes = 0;
		var rightAscensionHours = dso.RaDeg / 15.0;

		for (var sampleTime = startUtc; sampleTime <= endUtc; sampleTime = sampleTime.AddMinutes(SampleStepMinutes))
		{
			cancellationToken.ThrowIfCancellationRequested();

			var astroTime = new AstroTime(sampleTime);
			var horizon = Astronomy.Horizon(astroTime, observer, rightAscensionHours, dso.DecDeg, Refraction.Normal);

			if (horizon.altitude > maxAltitude)
			{
				maxAltitude = horizon.altitude;
			}

			if (horizon.altitude >= MinAltitudeDeg)
			{
				visibleMinutes += SampleStepMinutes;
			}
		}

		return new VisibilitySnapshot(visibleMinutes >= MinVisibleMinutes, maxAltitude);
	}

	private readonly record struct VisibilitySnapshot(bool IsVisible, double MaxAltitude);
}
