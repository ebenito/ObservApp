using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Astronomia;

public sealed class AstronomyWeatherServiceTests
{
	[Fact]
	public async Task GetForecastAsync_MapsSevenTimerScaleInverted_OneBestEightWorst()
	{
		var handler = new QueueHandler(
		[
			Ok(OpenMeteoJson(cloudCover: 10)),
			Ok(SevenTimerJson(init: "2026122300", timepoint: 21, seeing: 1, transparency: 8))
		]);

		var sut = new AstronomyWeatherService(new FakeHttpClientFactory(handler), NullLogger<AstronomyWeatherService>.Instance);

		var result = await sut.GetForecastAsync(40.4, -3.7, TestContext.Current.CancellationToken);

		var row = Assert.Single(result.Hourly);
		Assert.Equal(5, row.SeeingIndex);
		Assert.Equal(1, row.TransparencyIndex);
		Assert.Equal(1, row.SevenTimerSeeingScale);
		Assert.Equal(8, row.SevenTimerTransparencyScale);
		Assert.Equal("< 0.5\"", row.SeeingArcsecRange);
		Assert.Equal("> 1.0", row.TransparencyExtinctionRange);
		Assert.True(row.IsPlanetarySeeingSuitable);
		Assert.False(row.IsDeepSkyTransparencySuitable);
		Assert.Equal(1, row.SevenTimerLiftedIndex);
		Assert.False(row.IsSevenTimerFallback);
	}

	[Fact]
	public async Task GetForecastAsync_CloudCover100_ForcesScoreToZero()
	{
		var handler = new QueueHandler(
		[
			Ok(OpenMeteoJson(cloudCover: 100)),
			Ok(SevenTimerJson(init: "2026122300", timepoint: 21, seeing: 1, transparency: 1))
		]);

		var sut = new AstronomyWeatherService(new FakeHttpClientFactory(handler), NullLogger<AstronomyWeatherService>.Instance);

		var result = await sut.GetForecastAsync(40.4, -3.7, TestContext.Current.CancellationToken);

		var row = Assert.Single(result.Hourly);
		Assert.Equal(0, row.AstronomyQualityScore);
	}

	[Fact]
	public async Task GetForecastAsync_WhenSevenTimerFails_UsesFallbackWithoutBlockingOpenMeteo()
	{
		var handler = new QueueHandler(
		[
			Ok(OpenMeteoJson(cloudCover: 20)),
			new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
		]);

		var sut = new AstronomyWeatherService(new FakeHttpClientFactory(handler), NullLogger<AstronomyWeatherService>.Instance);

		var result = await sut.GetForecastAsync(40.4, -3.7, TestContext.Current.CancellationToken);

		var row = Assert.Single(result.Hourly);
		Assert.True(row.IsSevenTimerFallback);
		Assert.True(row.HasSeeingData);
		Assert.True(row.HasTransparencyData);
		Assert.Equal(AstronomyMetricSource.OpenMeteo, row.SeeingSource);
		Assert.Equal(AstronomyMetricSource.OpenMeteo, row.TransparencySource);
		Assert.NotNull(row.SeeingArcsecRange);
		Assert.NotNull(row.TransparencyExtinctionRange);
		Assert.Null(row.SevenTimerSeeingScale);
		Assert.Null(row.SevenTimerTransparencyScale);
		Assert.False(result.SevenTimerAvailable);
		Assert.Null(result.WarningCode);
	}

	[Fact]
	public async Task GetForecastAsync_UsesCacheByRoundedCoordinates()
	{
		var handler = new QueueHandler(
		[
			Ok(OpenMeteoJson(cloudCover: 20)),
			Ok(SevenTimerJson(init: "2026122300", timepoint: 21, seeing: 2, transparency: 2))
		]);

		var sut = new AstronomyWeatherService(new FakeHttpClientFactory(handler), NullLogger<AstronomyWeatherService>.Instance);

		var first = await sut.GetForecastAsync(40.401, -3.701, TestContext.Current.CancellationToken);
		var second = await sut.GetForecastAsync(40.404, -3.704, TestContext.Current.CancellationToken);

		Assert.Single(first.Hourly);
		Assert.Single(second.Hourly);
		Assert.Equal(2, handler.RequestCount);
	}

	[Fact]
	public void BuildSessionForecastWindow_WhenSessionStartsAtHalfHour_IncludesContainingHour()
	{
		var hourly = new List<HourlyAstronomyForecast>
		{
			NewHourlyRow(20),
			NewHourlyRow(21),
			NewHourlyRow(22),
			NewHourlyRow(23),
			NewHourlyRow(24)
		};
		var sessionUtc = new DateTime(2026, 12, 23, 20, 30, 0, DateTimeKind.Utc);

		var window = AstronomyForecastWindowBuilder.Build(hourly, sessionUtc, durationHours: 3);

		Assert.Equal([20, 21, 22, 23], window.Select(row => row.TimeUtc.Hour).ToArray());
	}

	[Fact]
	public async Task GetForecastAsync_AssignsThreeHourSevenTimerBlockToEachContainingUtcHour()
	{
		var handler = new QueueHandler(
		[
			Ok(OpenMeteoJsonWithTimes(21, 22, 23, 24)),
			Ok(SevenTimerJsonWithBlocks())
		]);

		var sut = new AstronomyWeatherService(new FakeHttpClientFactory(handler), NullLogger<AstronomyWeatherService>.Instance);
		var result = await sut.GetForecastAsync(40.4, -3.7, TestContext.Current.CancellationToken);

		Assert.Equal([2, 2, 2, 5], result.Hourly.Select(row => row.SevenTimerSeeingScale).ToArray());
		Assert.All(result.Hourly, row => Assert.False(row.IsSevenTimerFallback));
		Assert.All(result.Hourly, row => Assert.Equal(DateTimeKind.Utc, row.TimeUtc.Kind));
	}

	[Fact]
	public async Task GetForecastAsync_ParsesOpenMeteoTimesAsUtc()
	{
		var handler = new QueueHandler(
		[
			Ok(OpenMeteoJson(cloudCover: 0)),
			Ok(SevenTimerJson(init: "2026122300", timepoint: 21, seeing: 3, transparency: 3))
		]);

		var sut = new AstronomyWeatherService(new FakeHttpClientFactory(handler), NullLogger<AstronomyWeatherService>.Instance);
		var result = await sut.GetForecastAsync(40.4, -3.7, TestContext.Current.CancellationToken);

		Assert.Equal(DateTimeKind.Utc, Assert.Single(result.Hourly).TimeUtc.Kind);
		Assert.Equal("UTC", result.TimeZoneId);
	}

	private static HourlyAstronomyForecast NewHourlyRow(int hour)
		=> new()
		{
			TimeUtc = new DateTime(2026, 12, 23, hour % 24, 0, 0, DateTimeKind.Utc)
			.AddDays(hour >= 24 ? 1 : 0)
		};

	private static HttpResponseMessage Ok(string json)
		=> new(HttpStatusCode.OK)
		{
			Content = new StringContent(json, Encoding.UTF8, "application/json")
		};

	private static string OpenMeteoJson(int cloudCover)
	{
		return $$"""
		{
		  "timezone": "UTC",
		  "hourly": {
			"time": ["2026-12-23T21:00"],
			"cloud_cover": [{{cloudCover}}],
			"cloud_cover_low": [10],
			"cloud_cover_mid": [20],
			"cloud_cover_high": [30],
			"temperature_2m": [5.0],
			"relative_humidity_2m": [70],
			"dew_point_2m": [3.5],
			"precipitation_probability": [5],
			"precipitation": [0.0],
			"visibility": [10000],
			"wind_speed_10m": [8.0],
			"wind_gusts_10m": [12.0],
			"wind_speed_300hPa": [72.0],
			"wind_speed_250hPa": [90.0],
			"cape": [0.0],
			"lifted_index": [2.0]
		  }
		}
		""";
	}

	private static string OpenMeteoJsonWithTimes(params int[] hours)
	{
		var times = hours.Select(hour =>
			$"\"{(hour == 24 ? new DateTime(2026, 12, 24, 0, 0, 0) : new DateTime(2026, 12, 23, hour, 0, 0)):yyyy-MM-ddTHH:mm}\"");
		var values = string.Join(',', Enumerable.Repeat("0", hours.Length));
		var decimals = string.Join(',', Enumerable.Repeat("0.0", hours.Length));

		return $$"""
		{
		  "timezone": "UTC",
		  "hourly": {
			"time": [{{string.Join(',', times)}}],
			"cloud_cover": [{{values}}],
			"cloud_cover_low": [{{values}}],
			"cloud_cover_mid": [{{values}}],
			"cloud_cover_high": [{{values}}],
			"temperature_2m": [{{decimals}}],
			"relative_humidity_2m": [{{values}}],
			"dew_point_2m": [{{decimals}}],
			"precipitation_probability": [{{values}}],
			"precipitation": [{{decimals}}],
			"wind_speed_10m": [{{decimals}}],
			"wind_gusts_10m": [{{decimals}}],
			"wind_speed_300hPa": [{{decimals}}],
			"wind_speed_250hPa": [{{decimals}}]
		  }
		}
		""";
	}

	private static string SevenTimerJson(string init, int timepoint, int seeing, int transparency)
	{
		return $$"""
		{
		  "product": "astro",
		  "init": "{{init}}",
		  "dataseries": [
			{
			  "timepoint": {{timepoint}},
			  "cloudcover": 1,
			  "seeing": {{seeing}},
			  "transparency": {{transparency}},
			  "lifted_index": 1
			}
		  ]
		}
		""";
	}

	private static string SevenTimerJsonWithBlocks() => """
	{
	  "init": "2026122300",
	  "dataseries": [
		{ "timepoint": 21, "seeing": 2, "transparency": 2, "lifted_index": 1 },
		{ "timepoint": 24, "seeing": 5, "transparency": 5, "lifted_index": 0 }
	  ]
	}
	""";

	private sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
	{
		public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
	}

	private sealed class QueueHandler(IEnumerable<HttpResponseMessage> responses) : HttpMessageHandler
	{
		private readonly Queue<HttpResponseMessage> _responses = new(responses);

		public int RequestCount { get; private set; }

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			RequestCount++;
			if (_responses.Count == 0)
			{
				return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
			}

			return Task.FromResult(_responses.Dequeue());
		}
	}
}
