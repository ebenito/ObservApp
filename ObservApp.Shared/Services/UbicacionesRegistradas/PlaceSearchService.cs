namespace ObservApp.Shared.Services;

using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using ObservApp.Shared.Models;

public sealed class PlaceSearchService : IPlaceSearchService
{
	private readonly IHttpClientFactory _httpClientFactory;
	private readonly ILogger<PlaceSearchService> _logger;

	public string? LastError { get; private set; }

	public PlaceSearchService(
		IHttpClientFactory httpClientFactory,
		ILogger<PlaceSearchService> logger)
	{
		_httpClientFactory = httpClientFactory;
		_logger = logger;
	}

	public async Task<IReadOnlyList<PlaceSearchResult>> SearchAsync(
		string query,
		CancellationToken cancellationToken = default)
	{
		LastError = null;
		if (string.IsNullOrWhiteSpace(query))
		{
			return [];
		}

		try
		{
			var escapedQuery = Uri.EscapeDataString(query.Trim());
			var url = "https://nominatim.openstreetmap.org/search";
			url += $"?q={escapedQuery}&format=json&limit=6&accept-language={CultureInfo.CurrentUICulture.TwoLetterISOLanguageName}";

			var client = _httpClientFactory.CreateClient("PlaceSearch");
			using var request = new HttpRequestMessage(HttpMethod.Get, url);
			request.Headers.TryAddWithoutValidation("User-Agent", "ObservApp/1.0 (info@observapp.com)");
			request.Headers.TryAddWithoutValidation("Accept", "application/json");
			using var response = await client.SendAsync(request, cancellationToken);
			response.EnsureSuccessStatusCode();

			await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
			var dtos = await JsonSerializer.DeserializeAsync<List<NominatimResultDto>>(
				stream,
				cancellationToken: cancellationToken);

			return dtos?.Select(ToPlaceSearchResult).ToList() ?? [];
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			LastError = "PlaceSearchError";
			_logger.LogWarning(ex, "Error buscando la ubicación {Query}", query);
			return [];
		}
	}

	public async Task<double?> ResolveAltitudeAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken = default)
	{
		if (latitude is < -90 or > 90 || longitude is < -180 or > 180)
		{
			return null;
		}

		try
		{
			var lat = latitude.ToString(CultureInfo.InvariantCulture);
			var lon = longitude.ToString(CultureInfo.InvariantCulture);
			var url = $"https://api.open-meteo.com/v1/elevation?latitude={lat}&longitude={lon}";

			var client = _httpClientFactory.CreateClient("PlaceSearch");
			using var response = await client.GetAsync(url, cancellationToken);
			response.EnsureSuccessStatusCode();

			await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
			var result = await JsonSerializer.DeserializeAsync<OpenMeteoElevationResultDto>(
				stream,
				cancellationToken: cancellationToken);

			return result?.Elevation is { Length: > 0 }
				? Math.Round(result.Elevation[0])
				: null;
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Error resolviendo altitud para {Latitude},{Longitude}", latitude, longitude);
			return null;
		}
	}

	private static PlaceSearchResult ToPlaceSearchResult(NominatimResultDto dto)
	{
		var shortName = GetShortName(dto.DisplayName);
		return new PlaceSearchResult
		{
			DisplayName = dto.DisplayName,
			ShortName = shortName,
			Latitude = double.TryParse(dto.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
				? latitude
				: 0d,
			Longitude = double.TryParse(dto.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
				? longitude
				: 0d
		};
	}

	private static string GetShortName(string displayName)
	{
		return displayName.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
			?? displayName;
	}

	private sealed class NominatimResultDto
	{
		[JsonPropertyName("display_name")]
		public string DisplayName { get; set; } = string.Empty;

		[JsonPropertyName("lat")]
		public string Latitude { get; set; } = string.Empty;

		[JsonPropertyName("lon")]
		public string Longitude { get; set; } = string.Empty;
	}

	private sealed class OpenMeteoElevationResultDto
	{
		[JsonPropertyName("elevation")]
		public double[]? Elevation { get; set; }
	}
}
