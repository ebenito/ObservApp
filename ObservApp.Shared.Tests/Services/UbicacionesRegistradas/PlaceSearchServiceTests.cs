using System.Net;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.UbicacionesRegistradas;

public sealed class PlaceSearchServiceTests
{
	[Fact]
	public async Task SearchAsync_WhenNominatimReturnsResults_MapsCoordinatesAndName()
	{
		var handler = new StubHandler(HttpStatusCode.OK,
			"[{\"display_name\":\"Zarzuela del Galve, Madrid, España\",\"lat\":\"40.8000\",\"lon\":\"-3.8000\"}]");
		var sut = new PlaceSearchService(new StubHttpClientFactory(handler), NullLogger<PlaceSearchService>.Instance);

		var results = await sut.SearchAsync("Zarzuela del Galve", TestContext.Current.CancellationToken);

		var result = Assert.Single(results);
		Assert.Equal("Zarzuela del Galve", result.ShortName);
		Assert.Equal("Zarzuela del Galve, Madrid, España", result.DisplayName);
		Assert.Equal(40.8000, result.Latitude);
		Assert.Equal(-3.8000, result.Longitude);
		Assert.Null(sut.LastError);
	}

	[Fact]
	public async Task SearchAsync_WhenCalled_SendsNominatimRequiredHeaders()
	{
		var handler = new HeaderCapturingHandler(HttpStatusCode.OK,
			"[{\"display_name\":\"Madrid, España\",\"lat\":\"40.4168\",\"lon\":\"-3.7038\"}]");
		var sut = new PlaceSearchService(new StubHttpClientFactory(handler), NullLogger<PlaceSearchService>.Instance);

		await sut.SearchAsync("Madrid", TestContext.Current.CancellationToken);

		Assert.Contains(handler.RequestHeaders, header =>
			header.Key == "User-Agent" && header.Value.Contains("ObservApp/1.0", StringComparison.Ordinal));
		Assert.Contains(handler.RequestHeaders, header =>
			header.Key == "Accept" && header.Value.Contains("application/json", StringComparison.Ordinal));
	}

	[Fact]
	public async Task SearchAsync_WhenRequestFails_SetsErrorAndReturnsEmpty()
	{
		var handler = new StubHandler(HttpStatusCode.ServiceUnavailable, "unavailable");
		var sut = new PlaceSearchService(new StubHttpClientFactory(handler), NullLogger<PlaceSearchService>.Instance);

		var results = await sut.SearchAsync("Madrid", TestContext.Current.CancellationToken);

		Assert.Empty(results);
		Assert.Equal("PlaceSearchError", sut.LastError);
	}

	[Fact]
	public async Task SearchAsync_WhenQueryIsEmpty_ReturnsEmptyWithoutRequest()
	{
		var handler = new StubHandler(HttpStatusCode.OK, "[]");
		var sut = new PlaceSearchService(new StubHttpClientFactory(handler), NullLogger<PlaceSearchService>.Instance);

		var results = await sut.SearchAsync("  ", TestContext.Current.CancellationToken);

		Assert.Empty(results);
		Assert.Equal(0, handler.RequestCount);
	}

	[Theory]
	[InlineData(91, 0)]
	[InlineData(0, 181)]
	public async Task ResolveAltitudeAsync_WhenCoordinatesAreInvalid_ReturnsNull(double latitude, double longitude)
	{
		var handler = new StubHandler(HttpStatusCode.OK, "{\"elevation\":[700]}");
		var sut = new PlaceSearchService(new StubHttpClientFactory(handler), NullLogger<PlaceSearchService>.Instance);

		var altitude = await sut.ResolveAltitudeAsync(latitude, longitude, TestContext.Current.CancellationToken);

		Assert.Null(altitude);
		Assert.Equal(0, handler.RequestCount);
	}

	[Fact]
	public async Task ResolveAltitudeAsync_WhenElevationIsReturned_RoundsToMeters()
	{
		var handler = new StubHandler(HttpStatusCode.OK, "{\"elevation\":[700.6]}");
		var sut = new PlaceSearchService(new StubHttpClientFactory(handler), NullLogger<PlaceSearchService>.Instance);

		var altitude = await sut.ResolveAltitudeAsync(40.8, -3.8, TestContext.Current.CancellationToken);

		Assert.Equal(701d, altitude);
	}

	private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
	{
		public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
	}

	private sealed class HeaderCapturingHandler(HttpStatusCode statusCode, string content) : HttpMessageHandler
	{
		public Dictionary<string, string> RequestHeaders { get; } = new(StringComparer.OrdinalIgnoreCase);

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken)
		{
			foreach (var header in request.Headers)
			{
				RequestHeaders[header.Key] = string.Join(",", header.Value);
			}

			return Task.FromResult(new HttpResponseMessage(statusCode)
			{
				Content = new StringContent(content, Encoding.UTF8, "application/json")
			});
		}
	}

	private sealed class StubHandler(HttpStatusCode statusCode, string content) : HttpMessageHandler
	{
		public int RequestCount { get; private set; }

		protected override Task<HttpResponseMessage> SendAsync(
			HttpRequestMessage request,
			CancellationToken cancellationToken)
		{
			RequestCount++;
			return Task.FromResult(new HttpResponseMessage(statusCode)
			{
				Content = new StringContent(content, Encoding.UTF8, "application/json")
			});
		}
	}
}
