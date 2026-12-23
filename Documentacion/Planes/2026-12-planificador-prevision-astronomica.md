# Plan de implementación — Mejora de Planificación + Previsión astronómica

Fecha: 2026-12-23  
Estado: **Implementado y validado** — fases 0 a 5 completadas; quedan validaciones operativas/reales previas al despliegue y publicación de los hosts.

---

## 1) Objetivo funcional

Mejorar `/planificacion` para:

1. Buscar ubicación por nombre en mapa y autocompletar **latitud/longitud/altitud**.
2. Renombrar sección de objetivos según fecha:
   - pasada/presente: **Objetos observados**
   - futura: **Objetos planificados**
3. Mantener alta manual de objetos y añadir sugerencias automáticas de objetos visibles (tipo Efemérides) con checks para marcar vistos/planificados.
4. Añadir previsión meteorológica astronómica (nubes por capa, lluvia, viento, seeing, transparencia, jet stream, etc.) en una vista dedicada y reutilizable desde Planificación.

---

## 2) Estado actual detectado (base real)

- `Planificacion.razor` ya tiene edición de fecha/hora, ubicación manual/GPS/favoritas, seeing/transparency manual (1..5) y targets manuales.
- Ya existe búsqueda por nombre + mapa + altitud automática en `Pages/Ubicaciones/GestionUbicaciones.razor` (Nominatim + Open-Meteo elevación).
- `IEfemeridesAstronomyService` ya calcula visibilidad de DSO (`ComputeDsoVisibility`), reutilizable para sugerencias.
- No existe actualmente servicio astronómico-meteorológico unificado ni `PrevisionViewModel` ni `PrevisionAstronomica.razor`.

---

## 3) Decisiones de diseño propuestas

### 3.1 Ubicación por nombre en Planificación

- Reutilizar patrón de `GestionUbicaciones` (Nominatim + Open-Meteo elevación).
- Para evitar duplicación, extraer lógica HTTP a servicio compartido:
  - `IPlaceSearchService` (Nominatim)
  - `IElevationService` (Open-Meteo elevación)
- Integrar un bloque “Buscar ubicación” en `Planificacion.razor` + mini-mapa Leaflet (mismo JS existente `window.observApp.*`).

### 3.2 Objetos observados/planificados

- Título dinámico calculado en **hora local de la ubicación/sesión** (no con UTC “crudo”):
  - pasada/presente: `Plan_Section_Targets_Observed`
  - futura: `Plan_Section_Targets_Planned`
- Mantener la lista manual actual.
- Añadir bloque de “sugerencias visibles” en ventana de sesión **[hora_inicio, hora_inicio + 2-3 h]**.
- Reglas de selección de objetos principales:
  - **Luna**: incluir si está sobre el horizonte en la ventana.
  - **Planetas**: de Mercurio a Júpiter (sin Urano/Neptuno por defecto).
  - **DSO/dobles/asterismos**: priorizar clásicos prácticos (M13, M31, NGC 457, Albireo, Alcor/Mizar, M42, C-14/NGC 869+884 y equivalentes estacionales) evaluando visibilidad real en la franja.
  - Regla complementaria de ranking: altura >= 25°, al menos 1 h visible, magnitud <= 8, top 10 con máximo 4 por tipo.
  - Con Luna > 60% de iluminación: bajar el umbral de galaxias/nebulosas a magnitud <= 6.
- Cada sugerencia tendrá un único check de selección (añadir/quitar de la sesión).
- El contexto **observado** vs **planificado** se determina **solo** por la fecha/hora de la sesión comparada con la actual (sin toggle manual por objeto).
- Al marcar, se añade/actualiza `ObservationTarget` en `_session.Targets`.

### 3.3 Meteorología astronómica

Se implementa `IAstronomyWeatherService` + `AstronomyWeatherService` en Shared con consulta paralela:

- **Open-Meteo Forecast** (resolución 1h, 5 días)
- **7Timer ASTRO** (bloques 3h)

`Task.WhenAll` + resiliencia:

- Si Open-Meteo falla o hay excepción de red: error explícito (captura y logging) y sin datos.
- Si 7Timer falla/timeout: seguir mostrando Open-Meteo con fallback para seeing/transparency y flag de degradación.

Correcciones obligatorias del modelo meteo:

- Escala 7Timer invertida: `1` mejor y `8` peor tanto en seeing como transparencia.
- Mapeo correcto 1..8 -> 1..5: `mapped = 6 - Round(1 + ((value - 1) * 4/7))`.
- Score no aditivo con nubosidad: usar `score = fraccion_despejada × calidad_base` para evitar puntuaciones altas con cielo cubierto.
- Trabajar internamente en **UTC** para Open-Meteo y 7Timer; convertir a local solo en render.

CORS web:

- Validar explícitamente 7Timer desde navegador (fetch real en WASM).
- Si falla CORS: usar proxy (SSR local y alternativa para despliegue web antes de habilitar la función en producción).

---

## 4) Estructura de archivos (crear/modificar)

## Crear

### Shared

- `ObservApp.Shared/Models/Weather/OpenMeteoForecastDto.cs`
- `ObservApp.Shared/Models/Weather/SevenTimerAstroDto.cs`
- `ObservApp.Shared/Models/Weather/HourlyAstronomyForecast.cs`
- `ObservApp.Shared/Models/Weather/AstronomyForecastResult.cs`
- `ObservApp.Shared/Services/Astronomia/IAstronomyWeatherService.cs`
- `ObservApp.Shared/Services/Astronomia/AstronomyWeatherService.cs`
- `ObservApp.Shared/ViewModels/PrevisionViewModel.cs`
- `ObservApp.Shared/Pages/Prevision/PrevisionAstronomica.razor`
- `ObservApp.Shared/Pages/Prevision/PrevisionAstronomica.razor.css`
- `ObservApp.Shared/Services/Mapas/IPlaceSearchService.cs` *(recomendado para no duplicar lógica Nominatim)*
- `ObservApp.Shared/Services/Mapas/PlaceSearchService.cs`
- `ObservApp.Shared/Services/Mapas/IElevationService.cs` *(recomendado)*
- `ObservApp.Shared/Services/Mapas/ElevationService.cs`

### Tests

- `ObservApp.Shared.Tests/Services/Astronomia/AstronomyWeatherServiceTests.cs`
- `ObservApp.Shared.Tests/ViewModels/PrevisionViewModelTests.cs`

## Modificar

- `ObservApp.Shared/Pages/Planificacion/Planificacion.razor`
- `ObservApp.Shared/Pages/Planificacion/Planificacion.razor.css`
- `ObservApp.Shared/Layout/MainLayout.razor` (enlace de navegación a previsión)
- `ObservApp/MauiProgram.cs` (DI)
- `ObservApp.Web/Program.cs` (DI)
- `ObservApp.Web.Client/Program.cs` (DI)
- `ObservApp.Shared/Resources/Strings/App.es.resx`
- `ObservApp.Shared/Resources/Strings/App.en.resx`
- `ObservApp.Shared/Resources/Strings/App.fr.resx`
- `ObservApp.Shared/Resources/Strings/App.de.resx`
- `ObservApp.Shared/Resources/Strings/App.it.resx`
- `ObservApp.Shared/Resources/Strings/App.pt.resx`
- `ObservApp.Shared/Resources/Strings/App.ru.resx`
- `ObservApp.Shared/Resources/Strings/App.ar.resx`

---

## 5) Modelos C# (propuesta completa)

```csharp
namespace ObservApp.Shared.Models;

public sealed class HourlyAstronomyForecast
{
	public DateTime Time { get; init; }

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

	// Convertido desde Open-Meteo (250/300 hPa). Almacenado en m/s para la regla de seeing.
	public double JetStreamSpeedMs { get; init; }

	// 1..5 (5 = mejor)
	public int SeeingIndex { get; init; }
	public int TransparencyIndex { get; init; }

	// 0..100
	public int AstronomyQualityScore { get; init; }

	// Señales de apoyo UI
	public bool HasJetStreamAlert => JetStreamSpeedMs > 25.0;
	public bool IsSevenTimerFallback { get; init; }
}

public sealed class AstronomyForecastResult
{
	public IReadOnlyList<HourlyAstronomyForecast> Hourly { get; init; } = [];
	public string TimeZoneId { get; init; } = "UTC";
	public DateTime GeneratedAtUtc { get; init; } = DateTime.UtcNow;
	public bool SevenTimerAvailable { get; init; }
	public string? WarningMessage { get; init; }
}
```

```csharp
using System.Text.Json.Serialization;

namespace ObservApp.Shared.Models;

public sealed class OpenMeteoForecastDto
{
	[JsonPropertyName("timezone")]
	public string Timezone { get; set; } = "UTC";

	[JsonPropertyName("hourly")]
	public OpenMeteoHourlyDto Hourly { get; set; } = new();
}

public sealed class OpenMeteoHourlyDto
{
	[JsonPropertyName("time")] public List<string> Time { get; set; } = [];
	[JsonPropertyName("cloud_cover")] public List<int?> CloudCover { get; set; } = [];
	[JsonPropertyName("cloud_cover_low")] public List<int?> CloudCoverLow { get; set; } = [];
	[JsonPropertyName("cloud_cover_mid")] public List<int?> CloudCoverMid { get; set; } = [];
	[JsonPropertyName("cloud_cover_high")] public List<int?> CloudCoverHigh { get; set; } = [];
	[JsonPropertyName("temperature_2m")] public List<double?> Temperature2m { get; set; } = [];
	[JsonPropertyName("relative_humidity_2m")] public List<int?> RelativeHumidity2m { get; set; } = [];
	[JsonPropertyName("dew_point_2m")] public List<double?> DewPoint2m { get; set; } = [];
	[JsonPropertyName("precipitation_probability")] public List<int?> PrecipitationProbability { get; set; } = [];
	[JsonPropertyName("precipitation")] public List<double?> Precipitation { get; set; } = [];
	[JsonPropertyName("wind_speed_10m")] public List<double?> WindSpeed10m { get; set; } = [];
	[JsonPropertyName("wind_gusts_10m")] public List<double?> WindGusts10m { get; set; } = [];
	[JsonPropertyName("wind_speed_300hPa")] public List<double?> WindSpeed300hPa { get; set; } = [];
	[JsonPropertyName("wind_speed_250hPa")] public List<double?> WindSpeed250hPa { get; set; } = [];
	[JsonPropertyName("visibility")] public List<double?> Visibility { get; set; } = [];
	[JsonPropertyName("cape")] public List<double?> Cape { get; set; } = [];
	[JsonPropertyName("lifted_index")] public List<double?> LiftedIndex { get; set; } = [];
}

public sealed class SevenTimerAstroDto
{
	[JsonPropertyName("init")]
	public string Init { get; set; } = string.Empty; // yyyyMMddHH

	[JsonPropertyName("dataseries")]
	public List<SevenTimerPointDto> DataSeries { get; set; } = [];
}

public sealed class SevenTimerPointDto
{
	[JsonPropertyName("timepoint")] public int TimePointHours { get; set; }
	[JsonPropertyName("seeing")] public int? Seeing { get; set; } // 1..8
	[JsonPropertyName("transparency")] public int? Transparency { get; set; } // 1..8
	[JsonPropertyName("lifted_index")] public int? LiftedIndex { get; set; }
}
```

---

## 6) Servicio `AstronomyWeatherService` (implementación objetivo)

```csharp
namespace ObservApp.Shared.Services;

using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ObservApp.Shared.Models;

public interface IAstronomyWeatherService
{
	Task<AstronomyForecastResult?> GetForecastAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken = default);
}

public sealed class AstronomyWeatherService : IAstronomyWeatherService
{
	private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(60);
	private static readonly TimeSpan SevenTimerTimeout = TimeSpan.FromSeconds(4);

	private readonly IHttpClientFactory _httpClientFactory;
	private readonly ILogger<AstronomyWeatherService> _logger;

	private readonly ConcurrentDictionary<string, (DateTimeOffset ExpiresAt, AstronomyForecastResult Data)> _cache = new();

	public AstronomyWeatherService(
		IHttpClientFactory httpClientFactory,
		ILogger<AstronomyWeatherService> logger)
	{
		_httpClientFactory = httpClientFactory;
		_logger = logger;
	}

	public async Task<AstronomyForecastResult?> GetForecastAsync(
		double latitude,
		double longitude,
		CancellationToken cancellationToken = default)
	{
		var key = BuildCacheKey(latitude, longitude);
		if (_cache.TryGetValue(key, out var cached) && cached.ExpiresAt > DateTimeOffset.UtcNow)
		{
			return cached.Data;
		}

		var openMeteoTask = GetOpenMeteoAsync(latitude, longitude, cancellationToken);
		var sevenTimerTask = GetSevenTimerSafeAsync(latitude, longitude, cancellationToken);

		await Task.WhenAll(openMeteoTask, sevenTimerTask);

		var openMeteo = await openMeteoTask;
		if (openMeteo is null)
		{
			return null;
		}

		var sevenTimer = await sevenTimerTask; // puede ser null (fallback)

		var result = MergeHourly(openMeteo, sevenTimer);
		_cache[key] = (DateTimeOffset.UtcNow.Add(CacheTtl), result);

		return result;
	}

	private async Task<OpenMeteoForecastDto?> GetOpenMeteoAsync(double lat, double lon, CancellationToken ct)
	{
		try
		{
			var client = _httpClientFactory.CreateClient();
			var url = BuildOpenMeteoUrl(lat, lon);

			using var response = await client.GetAsync(url, ct);
			if (!response.IsSuccessStatusCode)
			{
				_logger.LogWarning("Open-Meteo devolvió {StatusCode} para {Lat},{Lon}", (int)response.StatusCode, lat, lon);
				return null;
			}

			await using var stream = await response.Content.ReadAsStreamAsync(ct);
			return await JsonSerializer.DeserializeAsync<OpenMeteoForecastDto>(stream, cancellationToken: ct);
		}
		catch (OperationCanceledException)
		{
			throw;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Error consultando Open-Meteo para {Lat},{Lon}", lat, lon);
			return null;
		}
	}

	private async Task<SevenTimerAstroDto?> GetSevenTimerSafeAsync(double lat, double lon, CancellationToken ct)
	{
		try
		{
			using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
			timeoutCts.CancelAfter(SevenTimerTimeout);

			var client = _httpClientFactory.CreateClient();
			var url = $"https://www.7timer.info/bin/astro.php?lon={lon.ToString(CultureInfo.InvariantCulture)}&lat={lat.ToString(CultureInfo.InvariantCulture)}&product=astro&output=json";

			using var response = await client.GetAsync(url, timeoutCts.Token);
			if (!response.IsSuccessStatusCode)
			{
				_logger.LogInformation("7Timer no disponible ({StatusCode}); se usará fallback", (int)response.StatusCode);
				return null;
			}

			await using var stream = await response.Content.ReadAsStreamAsync(timeoutCts.Token);
			return await JsonSerializer.DeserializeAsync<SevenTimerAstroDto>(stream, cancellationToken: timeoutCts.Token);
		}
		catch (OperationCanceledException)
		{
			_logger.LogInformation("7Timer timeout/cancel; se usará fallback.");
			return null;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Error consultando 7Timer; fallback activo.");
			return null;
		}
	}

	private static AstronomyForecastResult MergeHourly(OpenMeteoForecastDto om, SevenTimerAstroDto? st)
	{
		var hourly = new List<HourlyAstronomyForecast>();

		var stSeries = BuildSevenTimerTimeline(st);

		for (var i = 0; i < om.Hourly.Time.Count; i++)
		{
			var time = DateTime.Parse(om.Hourly.Time[i], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
			var stPoint = FindNearestSevenTimer(stSeries, time, maxDeltaMinutes: 90);

			var seeing = stPoint?.Seeing is int s ? MapScale1To8Into1To5(s) : EstimateSeeingFromOpenMeteo(om, i);
			var transparency = stPoint?.Transparency is int t ? MapScale1To8Into1To5(t) : EstimateTransparencyFromOpenMeteo(om, i);

			var jetKmh = Pick(om.Hourly.WindSpeed250hPa, i) ?? Pick(om.Hourly.WindSpeed300hPa, i) ?? 0d;
			var jetMs = jetKmh / 3.6;

			var item = new HourlyAstronomyForecast
			{
				Time = time,
				CloudCoverTotal = (int)(Pick(om.Hourly.CloudCover, i) ?? 0),
				CloudCoverLow = (int)(Pick(om.Hourly.CloudCoverLow, i) ?? 0),
				CloudCoverMid = (int)(Pick(om.Hourly.CloudCoverMid, i) ?? 0),
				CloudCoverHigh = (int)(Pick(om.Hourly.CloudCoverHigh, i) ?? 0),
				Temperature = Pick(om.Hourly.Temperature2m, i) ?? 0d,
				DewPoint = Pick(om.Hourly.DewPoint2m, i) ?? 0d,
				RelativeHumidity = (int)(Pick(om.Hourly.RelativeHumidity2m, i) ?? 0),
				PrecipitationMm = Pick(om.Hourly.Precipitation, i) ?? 0d,
				PrecipitationProbability = (int)(Pick(om.Hourly.PrecipitationProbability, i) ?? 0),
				WindSpeedKmh = Pick(om.Hourly.WindSpeed10m, i) ?? 0d,
				WindGustsKmh = Pick(om.Hourly.WindGusts10m, i) ?? 0d,
				JetStreamSpeedMs = jetMs,
				SeeingIndex = seeing,
				TransparencyIndex = transparency,
				AstronomyQualityScore = ComputeQualityScore(
					cloudTotal: (int)(Pick(om.Hourly.CloudCover, i) ?? 0),
					seeing: seeing,
					transparency: transparency,
					windKmh: Pick(om.Hourly.WindSpeed10m, i) ?? 0d,
					precipProbability: (int)(Pick(om.Hourly.PrecipitationProbability, i) ?? 0),
					jetMs: jetMs),
				IsSevenTimerFallback = stPoint is null
			};

			hourly.Add(item);
		}

		return new AstronomyForecastResult
		{
			Hourly = hourly,
			TimeZoneId = om.Timezone,
			SevenTimerAvailable = stSeries.Count > 0,
			WarningMessage = stSeries.Count > 0 ? null : "Forecast_Warning_SevenTimerUnavailable"
		};
	}

	private static List<(DateTime Time, int? Seeing, int? Transparency)> BuildSevenTimerTimeline(SevenTimerAstroDto? st)
	{
		if (st is null || string.IsNullOrWhiteSpace(st.Init) || st.DataSeries.Count == 0)
		{
			return [];
		}

		var init = DateTime.ParseExact(st.Init, "yyyyMMddHH", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

		return st.DataSeries
			.Select(x => (Time: init.AddHours(x.TimePointHours), x.Seeing, x.Transparency))
			.ToList();
	}

	private static (DateTime Time, int? Seeing, int? Transparency)? FindNearestSevenTimer(
		List<(DateTime Time, int? Seeing, int? Transparency)> series,
		DateTime target,
		int maxDeltaMinutes)
	{
		if (series.Count == 0) return null;

		var nearest = series
			.OrderBy(x => Math.Abs((x.Time - target).TotalMinutes))
			.First();

		return Math.Abs((nearest.Time - target).TotalMinutes) <= maxDeltaMinutes ? nearest : null;
	}

	private static int MapScale1To8Into1To5(int value)
	{
		var clamped = Math.Clamp(value, 1, 8);
		var direct = (int)Math.Round(1 + ((clamped - 1) * (4d / 7d)), MidpointRounding.AwayFromZero);
		return 6 - direct;
	}

	private static int EstimateSeeingFromOpenMeteo(OpenMeteoForecastDto om, int i)
	{
		var cloud = Pick(om.Hourly.CloudCover, i) ?? 100;
		var wind = Pick(om.Hourly.WindSpeed10m, i) ?? 40;
		var li = Pick(om.Hourly.LiftedIndex, i) ?? 6;

		var score = 5;
		if (cloud > 60) score--;
		if (wind > 20) score--;
		if (li < -2) score--;
		return Math.Clamp(score, 1, 5);
	}

	private static int EstimateTransparencyFromOpenMeteo(OpenMeteoForecastDto om, int i)
	{
		var humidity = Pick(om.Hourly.RelativeHumidity2m, i) ?? 100;
		var cloudHigh = Pick(om.Hourly.CloudCoverHigh, i) ?? 100;
		var precipProb = Pick(om.Hourly.PrecipitationProbability, i) ?? 100;

		var score = 5;
		if (humidity > 85) score--;
		if (cloudHigh > 60) score--;
		if (precipProb > 30) score--;
		return Math.Clamp(score, 1, 5);
	}

	private static int ComputeQualityScore(int cloudTotal, int seeing, int transparency, double windKmh, int precipProbability, double jetMs)
	{
		var clearFraction = (100 - Math.Clamp(cloudTotal, 0, 100)) / 100d;

		var seeingFactor = (seeing - 1) * 25;
		var transparencyFactor = (transparency - 1) * 25;
		var windPenalty = windKmh > 25 ? 15 : windKmh > 15 ? 8 : 0;
		var precipPenalty = precipProbability > 50 ? 20 : precipProbability > 20 ? 10 : 0;
		var jetPenalty = jetMs > 35 ? 20 : jetMs > 25 ? 10 : 0;

		var baseQuality = (int)Math.Round(
			seeingFactor * 0.40 +
			transparencyFactor * 0.35 +
			(100 - windPenalty) * 0.15 +
			(100 - precipPenalty - jetPenalty) * 0.10,
			MidpointRounding.AwayFromZero);

		var score = (int)Math.Round(baseQuality * clearFraction, MidpointRounding.AwayFromZero);
		return Math.Clamp(score, 0, 100);
	}

	private static T? Pick<T>(IReadOnlyList<T?> list, int index) where T : struct
		=> index >= 0 && index < list.Count ? list[index] : null;

	private static string BuildCacheKey(double lat, double lon)
	{
		var lat2 = Math.Round(lat, 2, MidpointRounding.AwayFromZero);
		var lon2 = Math.Round(lon, 2, MidpointRounding.AwayFromZero);
		return $"{lat2.ToString("F2", CultureInfo.InvariantCulture)}:{lon2.ToString("F2", CultureInfo.InvariantCulture)}";
	}

	private static string BuildOpenMeteoUrl(double lat, double lon)
	{
		var latS = lat.ToString(CultureInfo.InvariantCulture);
		var lonS = lon.ToString(CultureInfo.InvariantCulture);

		return "https://api.open-meteo.com/v1/forecast" +
			   $"?latitude={latS}&longitude={lonS}" +
			   "&timezone=UTC&forecast_days=5" +
			   "&hourly=cloud_cover,cloud_cover_low,cloud_cover_mid,cloud_cover_high," +
			   "temperature_2m,relative_humidity_2m,dew_point_2m,precipitation_probability," +
			   "precipitation,visibility,wind_speed_10m,wind_gusts_10m,wind_speed_300hPa," +
			   "wind_speed_250hPa,cape,lifted_index";
	}
}
```

---

## 7) Integración UI/ViewModel (fase de implementación)

### 7.1 `PrevisionViewModel`

- Dependencias:
  - `IAstronomyWeatherService`
  - `ILocationStateService` *(ubicación activa real en proyecto)*
  - `AppState` *(solo contexto de auth/estado global, no ubicación)*
- Estado:
  - `Latitude`, `Longitude`, `AltitudeMeters`, `LocationLabel`
  - `ObservableCollection<HourlyAstronomyForecast> HourlyForecast`
  - `IsLoading`, `ErrorMessage`, `WarningMessage`
- Comandos:
  - `[RelayCommand] RefreshAsync()`
  - `[RelayCommand] UseGpsAsync()` (si se decide exponer desde previsión)

### 7.2 `PrevisionAstronomica.razor`

- Ruta: `/prevision` (pública, enlazada en menú junto a Efemérides).
- Tabla horaria (5 días) con color semafórico por `AstronomyQualityScore`:
  - 80-100: óptimo (azul/verde)
  - 60-79: aceptable (verde/amarillo)
  - 40-59: regular
  - <40: desfavorable (naranja/rojo)
- Columnas principales:
  - Hora
  - Nubes total/bajas/medias/altas
  - Lluvia prob/mm
  - Viento/rachas
  - Jet stream + alerta
  - Seeing / Transparency (1..5)
  - Condensación (HasDewRisk)
  - Score

### 7.3 Integración en `Planificacion.razor`

- Bloque de búsqueda de ubicación (texto + resultados + mapa + autocompletado).
- Lógica de nombre dinámico para sección de objetivos.
- Bloque “Sugeridos para esta noche/sesión” con checks y botón “Añadir seleccionados”.
- Al cambiar fecha/hora/ubicación:
  - recalcular sugerencias de objetos
  - traer forecast horario cercano y autocompletar `Seeing`/`Transparency` de la hora de sesión (con override manual posible).

---

## 8) DI y registro

En los tres hosts:

- `AddHttpClient()` (ya existe; reutilizar)
- Registrar:
  - `IAstronomyWeatherService -> AstronomyWeatherService` como **Singleton** (para que la caché sea efectiva)
  - (si se aprueba) `IPlaceSearchService -> PlaceSearchService`
  - (si se aprueba) `IElevationService -> ElevationService`
- `PrevisionViewModel` como `AddTransient`.

---

## 9) Localización (claves nuevas, ejemplo)

Prefijos propuestos:

- `Forecast_*` (pantalla previsión)
- `Nav_Forecast`
- `Plan_Section_Targets_Observed`, `Plan_Section_Targets_Planned`
- `Plan_LocationSearch_*`
- `Plan_Suggestions_*`
- `Plan_Forecast_*`

Se añadirán en los 8 `.resx` (es/en/fr/de/it/pt/ru/ar) en el mismo commit.

---

## 10) Plan de pruebas

1. **Unit tests servicio meteo**
   - merge 1h/3h correcto
   - fallback sin 7Timer
   - mapeo 1..8 -> 1..5 invertido (1 mejor, 8 peor)
   - score multiplicativo por nubosidad (`clearFraction × baseQuality`)
   - score 0..100 y reglas de jet/dew
   - caché 60 min por coord redondeada
   - consistencia temporal en UTC (sin desfases por zona horaria del dispositivo)
2. **Unit tests ViewModel**
   - carga de ubicación activa
   - refresco y estados loading/error
3. **Pruebas manuales UI**
   - búsqueda de ubicación en planificador
   - autocompletado lat/lon/alt
   - título dinámico observado/planificado
   - checks de sugeridos y persistencia en targets
   - autocompletado seeing/transparency al crear sesión
   - navegación a `/prevision`

Validación técnica:

- `dotnet build ObservApp.slnx`
- `dotnet test ObservApp.Shared.Tests/`

---

## 11) Decisiones cerradas y requisitos previos de despliegue

1. **Persistencia de altitud en sesión**: confirmado.
   - Añadir columna `altitude_m DOUBLE PRECISION NULL` en `observation_sessions`.
   - Actualizar modelo y guardado/carga en app.
   - Documentar como **migración obligatoria previa al despliegue** (si no, fallará guardado en runtime).
2. **Conjunto de objetos principales**: confirmado con regla práctica + lista de clásicos.
3. **Navegación**: ruta pública `/prevision` y entrada de menú `Nav_Forecast` junto a Efemérides.
4. **CORS 7Timer en WASM**: verificación real obligatoria antes de activar la integración en web publicada.

---

## 12) Propuesta de ejecución por fases

- **Fase 0 (nueva, previa)**: fechas/zonas horarias + migración de altitud + cálculo de ventana nocturna.
  - Corregir bug existente al reabrir sesiones (UTC -> local en formulario).
  - Añadir migración `altitude_m` y documentación de prerequisito de despliegue.
  - Dejar base temporal en UTC en servicios y conversión local en UI.
- **Fase 1**: Servicio meteo + modelos + tests.
- **Fase 2**: `PrevisionViewModel` + página `PrevisionAstronomica` + navegación `/prevision`.
- **Fase 3**: búsqueda por nombre y mapa en planificador.
- **Fase 4**: sugerencias de objetos + checks + título dinámico + autocompletado seeing/transparency.
- **Fase 5**: localización completa (8 idiomas) + ajuste visual + validación final build/tests.

---

## 13) Estado de implementación

- Fase 0: fechas UTC/local, altitud persistida, migraciones y verificación Supabase implementadas.
- Fase 1: servicio meteo Open-Meteo/7Timer, caché, fallback y proxy implementados.
- Fase 2: `/prevision`, ViewModel, navegación y localización implementados.
- Fase 3: búsqueda por nombre, mapa y autocompletado de ubicación implementados.
- Fase 4: sugerencias de objetos, nombre dinámico observado/planificado y seeing/transparencia implementados.
- Fase 5: recursos de 8 idiomas, navegación `/prevision`, ajuste visual responsive, estrellas normalizadas y ventana horaria meteológica implementados.

Validación final:
- `dotnet test ObservApp.Shared.Tests/`: 371 correctos, 1 omitido por credenciales de integración.
- `dotnet build ObservApp.slnx -m:1`: compilación correcta, sin warnings ni errores.
- `npm test` en `api/`: 6 tests correctos.
- Pruebas específicas de localización, meteo, búsqueda de ubicación y observaciones: correctas.

## Pendientes operativos y manuales

1. Aplicar y confirmar las migraciones Supabase en el entorno publicado, especialmente `observation_sessions` y su verificación completa.
2. Ejecutar el test autenticado de `SupabaseService` con las variables `SUPABASE_URL`, `SUPABASE_ANON_KEY`, `OBSAPP_TEST_EMAIL` y `OBSAPP_TEST_PASSWORD`.
3. Verificar desde el navegador publicado el proxy de 7Timer y el fallback si el proveedor directo falla.
4. Validar manualmente en MAUI y web: búsqueda de ubicación, elevación, mapa, fecha/hora, sugerencias, checks observados/planificados, seeing/transparencia y guardado/edición.
5. Publicar MAUI, WASM/SSR y Azure Functions después de completar las comprobaciones anteriores.

## 14) Incidencia abierta — parpadeo al cargar planificación existente

Síntoma observado en runtime:
- Al abrir una planificación guardada, la pantalla muestra datos, luego se limpia y vuelve a cargar (parpadeo perceptible).

Análisis realizado:
- El flujo actual de `Planificacion.razor` mezcla lógica de carga, navegación por parámetros, mapa y refrescos asíncronos en el code-behind del componente.
- En determinados ciclos de navegación/parámetros, se producen transiciones de estado que siguen provocando un repintado visual no deseado.

Cambios aplicados para mitigarlo (parcial):
1. Resolución robusta del `id` de sesión (ruta/query + fallback de query real de URL).
2. Guardas para evitar `ResetAsNewSession()` en estados transitorios.
3. Carga no destructiva: mantener el formulario visible en recargas, mostrando indicador ligero en vez de vaciar toda la vista.

Estado actual:
- Mejora parcial, pero la incidencia no está completamente resuelta.

Pendiente técnico:
- Refactorizar `Planificacion` a patrón MVVM completo (`PlanificacionViewModel`) para centralizar estado y comandos asíncronos, evitando que la vista gestione lógica de carga compleja y reduciendo repintados no controlados.
