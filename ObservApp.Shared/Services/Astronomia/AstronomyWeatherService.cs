namespace ObservApp.Shared.Services;

using System.Collections.Concurrent;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ObservApp.Shared.Models;

public sealed class AstronomyWeatherService : IAstronomyWeatherService
{
	private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(60);
	private static readonly TimeSpan SevenTimerTimeout = TimeSpan.FromSeconds(4);

	private readonly IHttpClientFactory _httpClientFactory;
	private readonly ILogger<AstronomyWeatherService> _logger;

	private readonly ConcurrentDictionary<string, CacheItem> _cache = new();

	private sealed record CacheItem(DateTimeOffset ExpiresAtUtc, AstronomyForecastResult Data);

	public AstronomyWeatherService(
		IHttpClientFactory httpClientFactory,
		ILogger<AstronomyWeatherService> logger)
	{
		_httpClientFactory = httpClientFactory;
		_logger = logger;
	}

	public async Task<AstronomyForecastResult> GetForecastAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken = default)
	{
		var cacheKey = BuildCacheKey(latitude, longitude);
		if (_cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAtUtc > DateTimeOffset.UtcNow)
		{
			return cached.Data;
		}

		var openMeteoTask = GetOpenMeteoAsync(latitude, longitude, cancellationToken);
		var sevenTimerTask = GetSevenTimerSafeAsync(latitude, longitude, cancellationToken);
		await Task.WhenAll(openMeteoTask, sevenTimerTask);

		var openMeteo = await openMeteoTask;
		if (openMeteo is null)
		{
			return new AstronomyForecastResult
			{
				ErrorCode = "Forecast_Error_OpenMeteoUnavailable",
				WarningCode = null,
				SevenTimerAvailable = false,
				TimeZoneId = "UTC",
				Hourly = []
			};
		}

		var sevenTimer = await sevenTimerTask;
		var result = MergeHourly(openMeteo, sevenTimer);
		_cache[cacheKey] = new CacheItem(DateTimeOffset.UtcNow.Add(CacheTtl), result);

		return result;
	}

	private async Task<OpenMeteoForecastDto?> GetOpenMeteoAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken)
	{
		try
		{
			var client = _httpClientFactory.CreateClient();
			using var response = await client.GetAsync(BuildOpenMeteoUrl(latitude, longitude), cancellationToken);
			if (!response.IsSuccessStatusCode)
			{
				_logger.LogWarning("Open-Meteo devolvió {StatusCode} para {Latitude},{Longitude}", (int)response.StatusCode, latitude, longitude);
				return null;
			}

			await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
			return await JsonSerializer.DeserializeAsync<OpenMeteoForecastDto>(stream, cancellationToken: cancellationToken);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Error consultando Open-Meteo para {Latitude},{Longitude}", latitude, longitude);
			return null;
		}
	}

	private async Task<SevenTimerAstroDto?> GetSevenTimerSafeAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken)
	{
		var direct = await GetSevenTimerFromUrlAsync(
			BuildSevenTimerDirectUrl(latitude, longitude),
			"directo",
			cancellationToken);
		if (direct is not null)
		{
			return direct;
		}

		var proxy = await GetSevenTimerFromUrlAsync(
			BuildSevenTimerProxyUrl(latitude, longitude),
			"proxy",
			cancellationToken,
			preferProxyClient: true);

		return proxy;
	}

	private async Task<SevenTimerAstroDto?> GetSevenTimerFromUrlAsync(
		string url,
		string source,
		CancellationToken cancellationToken,
		bool preferProxyClient = false)
	{
		try
		{
			using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			timeout.CancelAfter(SevenTimerTimeout);

			var client = preferProxyClient
				? _httpClientFactory.CreateClient("WeatherProxy")
				: _httpClientFactory.CreateClient();

			if (preferProxyClient && client.BaseAddress is null)
			{
				return null;
			}

			using var response = await client.GetAsync(url, timeout.Token);
			if (!response.IsSuccessStatusCode)
			{
				_logger.LogInformation("7Timer ({Source}) devolvió {StatusCode}", source, (int)response.StatusCode);
				return null;
			}

			await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
			return await JsonSerializer.DeserializeAsync<SevenTimerAstroDto>(stream, cancellationToken: timeout.Token);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
			_logger.LogInformation("7Timer ({Source}) timeout/cancelado", source);
			return null;
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (HttpRequestException ex)
		{
			_logger.LogInformation(ex, "Error HTTP consultando 7Timer ({Source})", source);
			return null;
		}
		catch (InvalidOperationException ex)
		{
			_logger.LogInformation(ex, "Cliente sin BaseAddress para 7Timer ({Source})", source);
			return null;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Error consultando 7Timer ({Source})", source);
			return null;
		}
	}

	private static AstronomyForecastResult MergeHourly(OpenMeteoForecastDto openMeteo, SevenTimerAstroDto? sevenTimer)
	{
		var series = BuildSevenTimerTimeline(sevenTimer);
		var rows = new List<HourlyAstronomyForecast>(openMeteo.Hourly.Time.Count);

		for (var i = 0; i < openMeteo.Hourly.Time.Count; i++)
		{
			var timeUtc = DateTime.Parse(
				openMeteo.Hourly.Time[i],
				CultureInfo.InvariantCulture,
				DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

			var sevenTimerPoint = FindContainingSevenTimer(series, timeUtc);
			var seeingRaw = NormalizeSevenTimerScale(sevenTimerPoint?.Seeing);
			var transparencyRaw = NormalizeSevenTimerScale(sevenTimerPoint?.Transparency);
			var seeingSource = AstronomyMetricSource.Unavailable;
			var transparencySource = AstronomyMetricSource.Unavailable;

			if (seeingRaw.HasValue)
			{
				seeingSource = AstronomyMetricSource.SevenTimer;
			}
			else
			{
				seeingRaw = EstimateSeeingScaleFromOpenMeteo(openMeteo, i);
				if (seeingRaw.HasValue)
				{
					seeingSource = AstronomyMetricSource.OpenMeteo;
				}
			}

			if (transparencyRaw.HasValue)
			{
				transparencySource = AstronomyMetricSource.SevenTimer;
			}
			else
			{
				transparencyRaw = EstimateTransparencyScaleFromOpenMeteo(openMeteo, i);
				if (transparencyRaw.HasValue)
				{
					transparencySource = AstronomyMetricSource.OpenMeteo;
				}
			}

			var seeing = seeingRaw.HasValue ? MapScale1To8Into1To5(seeingRaw.Value) : 0;
			var transparency = transparencyRaw.HasValue ? MapScale1To8Into1To5(transparencyRaw.Value) : 0;

			var jetKmh = Pick(openMeteo.Hourly.WindSpeed250hPa, i)
				?? Pick(openMeteo.Hourly.WindSpeed300hPa, i)
				?? 0d;
			var jetMs = jetKmh / 3.6;

			rows.Add(new HourlyAstronomyForecast
			{
				TimeUtc = timeUtc,
				CloudCoverTotal = (int)(Pick(openMeteo.Hourly.CloudCover, i) ?? 0),
				CloudCoverLow = (int)(Pick(openMeteo.Hourly.CloudCoverLow, i) ?? 0),
				CloudCoverMid = (int)(Pick(openMeteo.Hourly.CloudCoverMid, i) ?? 0),
				CloudCoverHigh = (int)(Pick(openMeteo.Hourly.CloudCoverHigh, i) ?? 0),
				Temperature = Pick(openMeteo.Hourly.Temperature2m, i) ?? 0d,
				DewPoint = Pick(openMeteo.Hourly.DewPoint2m, i) ?? 0d,
				RelativeHumidity = (int)(Pick(openMeteo.Hourly.RelativeHumidity2m, i) ?? 0),
				PrecipitationMm = Pick(openMeteo.Hourly.Precipitation, i) ?? 0d,
				PrecipitationProbability = (int)(Pick(openMeteo.Hourly.PrecipitationProbability, i) ?? 0),
				WindSpeedKmh = Pick(openMeteo.Hourly.WindSpeed10m, i) ?? 0d,
				WindGustsKmh = Pick(openMeteo.Hourly.WindGusts10m, i) ?? 0d,
				JetStreamSpeedMs = jetMs,
				SevenTimerSeeingScale = seeingSource == AstronomyMetricSource.SevenTimer ? seeingRaw : null,
				SevenTimerTransparencyScale = transparencySource == AstronomyMetricSource.SevenTimer ? transparencyRaw : null,
				SevenTimerLiftedIndex = sevenTimerPoint?.LiftedIndex,
				SeeingArcsecRange = seeingRaw.HasValue ? MapSeeingToArcsecRange(seeingRaw.Value) : null,
				TransparencyExtinctionRange = transparencyRaw.HasValue
					? MapTransparencyToExtinctionRange(transparencyRaw.Value)
					: null,
				SeeingIndex = seeing,
				TransparencyIndex = transparency,
				SeeingSource = seeingSource,
				TransparencySource = transparencySource,
				AstronomyQualityScore = ComputeQualityScore(
					cloudTotal: (int)(Pick(openMeteo.Hourly.CloudCover, i) ?? 0),
					cloudLow: (int)(Pick(openMeteo.Hourly.CloudCoverLow, i) ?? 0),
					cloudMid: (int)(Pick(openMeteo.Hourly.CloudCoverMid, i) ?? 0),
					cloudHigh: (int)(Pick(openMeteo.Hourly.CloudCoverHigh, i) ?? 0),
					seeing: seeing,
					transparency: transparency,
					windKmh: Pick(openMeteo.Hourly.WindSpeed10m, i) ?? 0d,
					windGustsKmh: Pick(openMeteo.Hourly.WindGusts10m, i) ?? 0d,
					precipitationProbability: (int)(Pick(openMeteo.Hourly.PrecipitationProbability, i) ?? 0),
					dewPoint: Pick(openMeteo.Hourly.DewPoint2m, i) ?? 0d,
					temperature: Pick(openMeteo.Hourly.Temperature2m, i) ?? 0d,
					jetMs: jetMs),
				IsSevenTimerFallback = seeingSource == AstronomyMetricSource.OpenMeteo || transparencySource == AstronomyMetricSource.OpenMeteo
			});
		}

		return new AstronomyForecastResult
		{
			Hourly = rows,
			TimeZoneId = "UTC",
			GeneratedAtUtc = DateTime.UtcNow,
			SevenTimerAvailable = series.Count > 0,
			WarningCode = series.Count == 0
				? null
				: rows.Any(row => !row.HasSeeingData || !row.HasTransparencyData)
					? "Forecast_Warning_SevenTimerUnavailable"
					: null
		};
	}

	private static List<SevenTimerTimelinePoint> BuildSevenTimerTimeline(SevenTimerAstroDto? source)
	{
		if (source is null || string.IsNullOrWhiteSpace(source.Init) || source.DataSeries.Count == 0)
		{
			return [];
		}

		var initUtc = DateTime.ParseExact(
			source.Init,
			"yyyyMMddHH",
			CultureInfo.InvariantCulture,
			DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

		return source.DataSeries
			.Select(item => new SevenTimerTimelinePoint(
				initUtc.AddHours(item.TimePointHours),
				item.Seeing,
				item.Transparency,
				item.LiftedIndex))
			.OrderBy(item => item.TimeUtc)
			.ToList();
	}

	private static SevenTimerTimelinePoint? FindContainingSevenTimer(
		IReadOnlyList<SevenTimerTimelinePoint> series,
		DateTime targetUtc)
	{
		return series.LastOrDefault(point =>
			point.TimeUtc <= targetUtc && targetUtc < point.TimeUtc.AddHours(3));
	}

	private sealed record SevenTimerTimelinePoint(
		DateTime TimeUtc,
		int? Seeing,
		int? Transparency,
		int? LiftedIndex);

	private static int? NormalizeSevenTimerScale(int? value)
		=> value is >= 1 and <= 8 ? value : null;

	private static int? EstimateSeeingScaleFromOpenMeteo(OpenMeteoForecastDto source, int index)
	{
		var wind = Pick(source.Hourly.WindSpeed10m, index);
		var gust = Pick(source.Hourly.WindGusts10m, index);
		var cloud = Pick(source.Hourly.CloudCover, index);
		if (!wind.HasValue && !gust.HasValue && !cloud.HasValue)
		{
			return null;
		}

		var effectiveWind = gust ?? wind;
		var scale = 2;
		if (effectiveWind.HasValue)
		{
			if (effectiveWind.Value > 10) scale++;
			if (effectiveWind.Value > 20) scale++;
			if (effectiveWind.Value > 30) scale++;
		}
		if (cloud.HasValue)
		{
			if (cloud.Value > 30) scale++;
			if (cloud.Value > 70) scale++;
		}

		return Math.Clamp(scale, 1, 8);
	}

	private static int? EstimateTransparencyScaleFromOpenMeteo(OpenMeteoForecastDto source, int index)
	{
		var humidity = Pick(source.Hourly.RelativeHumidity2m, index);
		var cloudHigh = Pick(source.Hourly.CloudCoverHigh, index);
		var precipitationProbability = Pick(source.Hourly.PrecipitationProbability, index);
		if (!humidity.HasValue && !cloudHigh.HasValue && !precipitationProbability.HasValue)
		{
			return null;
		}

		var scale = 2;
		if (humidity.HasValue)
		{
			if (humidity.Value > 60) scale++;
			if (humidity.Value > 75) scale++;
			if (humidity.Value > 85) scale++;
		}
		if (cloudHigh.HasValue)
		{
			if (cloudHigh.Value > 20) scale++;
			if (cloudHigh.Value > 60) scale++;
		}
		if (precipitationProbability.HasValue && precipitationProbability.Value > 30)
		{
			scale++;
		}

		return Math.Clamp(scale, 1, 8);
	}

	private static int MapScale1To8Into1To5(int value)
	{
		var clamped = Math.Clamp(value, 1, 8);
		var direct = (int)Math.Round(1 + ((clamped - 1) * (4d / 7d)), MidpointRounding.AwayFromZero);
		return 6 - direct;
	}

	private static string MapSeeingToArcsecRange(int value) => value switch
	{
		1 => "< 0.5\"",
		2 => "0.5\"–0.75\"",
		3 => "0.75\"–1.0\"",
		4 => "1.0\"–1.25\"",
		5 => "1.25\"–1.5\"",
		6 => "1.5\"–2.0\"",
		7 => "2.0\"–2.5\"",
		_ => "> 2.5\""
	};

	private static string MapTransparencyToExtinctionRange(int value) => value switch
	{
		1 => "< 0.3",
		2 => "0.3–0.4",
		3 => "0.4–0.5",
		4 => "0.5–0.6",
		5 => "0.6–0.7",
		6 => "0.7–0.85",
		7 => "0.85–1.0",
		_ => "> 1.0"
	};

	private static int ComputeQualityScore(
		int cloudTotal,
		int cloudLow,
		int cloudMid,
		int cloudHigh,
		int seeing,
		int transparency,
		double windKmh,
		double windGustsKmh,
		int precipitationProbability,
		double dewPoint,
		double temperature,
		double jetMs)
	{
		var layerWeightedCloud = (int)Math.Round(
			cloudLow * 0.60 + cloudMid * 0.80 + cloudHigh * 1.0,
			MidpointRounding.AwayFromZero);
		var effectiveCloud = Math.Max(cloudTotal, layerWeightedCloud);
		var clearFraction = (100 - Math.Clamp(effectiveCloud, 0, 100)) / 100d;

		var windPenalty = windKmh > 25 ? 18 : windKmh > 15 ? 9 : 0;
		var gustPenalty = windGustsKmh > 40 ? 12 : windGustsKmh > 25 ? 6 : 0;
		var precipitationPenalty = precipitationProbability > 70 ? 30 : precipitationProbability > 30 ? 12 : 0;
		var dewPenalty = temperature - dewPoint <= 1 ? 15 : temperature - dewPoint <= 2 ? 7 : 0;
		var jetPenalty = jetMs > 35 ? 12 : jetMs > 25 ? 6 : 0;
		var weatherQuality = Math.Max(0, 100 - windPenalty - gustPenalty - precipitationPenalty - dewPenalty - jetPenalty);

		var opticalScores = new List<int>(2);
		if (seeing > 0)
		{
			opticalScores.Add((seeing - 1) * 25);
		}
		if (transparency > 0)
		{
			opticalScores.Add((transparency - 1) * 25);
		}

		var baseQuality = opticalScores.Count == 0
			? weatherQuality
			: weatherQuality * 0.70 + opticalScores.Average() * 0.30;

		return Math.Clamp(
			(int)Math.Round(baseQuality * clearFraction, MidpointRounding.AwayFromZero),
			0,
			100);
	}

	private static T? Pick<T>(IReadOnlyList<T?> list, int index)
		where T : struct
	{
		return index >= 0 && index < list.Count ? list[index] : null;
	}

	private static string BuildCacheKey(double latitude, double longitude)
	{
		var lat = Math.Round(latitude, 2, MidpointRounding.AwayFromZero);
		var lon = Math.Round(longitude, 2, MidpointRounding.AwayFromZero);
		return $"{lat.ToString("F2", CultureInfo.InvariantCulture)}:{lon.ToString("F2", CultureInfo.InvariantCulture)}";
	}

	private static string BuildSevenTimerDirectUrl(double latitude, double longitude)
	{
		return $"https://www.7timer.info/bin/astro.php?lon={longitude.ToString(CultureInfo.InvariantCulture)}&lat={latitude.ToString(CultureInfo.InvariantCulture)}&product=astro&output=json";
	}

	private static string BuildSevenTimerProxyUrl(double latitude, double longitude)
	{
		return $"/api/astro-7timer-proxy?lon={longitude.ToString(CultureInfo.InvariantCulture)}&lat={latitude.ToString(CultureInfo.InvariantCulture)}";
	}

	private static string BuildOpenMeteoUrl(double latitude, double longitude)
	{
		var lat = latitude.ToString(CultureInfo.InvariantCulture);
		var lon = longitude.ToString(CultureInfo.InvariantCulture);

		return "https://api.open-meteo.com/v1/forecast" +
			$"?latitude={lat}&longitude={lon}" +
			"&timezone=UTC&forecast_days=5" +
			"&hourly=cloud_cover,cloud_cover_low,cloud_cover_mid,cloud_cover_high," +
			"temperature_2m,relative_humidity_2m,dew_point_2m,precipitation_probability," +
			"precipitation,visibility,wind_speed_10m,wind_gusts_10m,wind_speed_300hPa," +
			"wind_speed_250hPa";
	}
}
