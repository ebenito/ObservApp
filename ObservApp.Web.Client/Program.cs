using System.Globalization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using ObservApp.Shared.Services;
using ObservApp.Shared.State;
using ObservApp.Shared.ViewModels;
using ObservApp.Web.Client.Services;
using Microsoft.Extensions.Localization;
using Supabase;
using Syncfusion.Blazor;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

RegisterGlobalExceptionHooks();

using var startupConfigHttp = new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
// En modo HOSTED: la configuración del cliente llega desde /api/client-config.
// En modo STANDALONE: cargar appsettings.Local.json desde wwwroot.
#if STANDALONE_WASM
await LoadOptionalConfigurationAsync("appsettings.Local.json");
#else
await LoadOptionalConfigurationAsync("api/client-config");
#endif

async Task LoadOptionalConfigurationAsync(string relativeUrl)
{
	try
	{
		var json = await startupConfigHttp.GetStringAsync(relativeUrl);
		try { Console.WriteLine($"[ConfigLoad] configuración cargada desde {relativeUrl}"); } catch { }

		var bytes = System.Text.Encoding.UTF8.GetBytes(json);
		await using var ms = new System.IO.MemoryStream(bytes);
		builder.Configuration.AddJsonStream(ms);
	}
	catch (System.Net.Http.HttpRequestException hre)
	{
		try { Console.WriteLine($"[ConfigLoad][HTTP] {relativeUrl} no disponible: {hre.Message}"); } catch { }
	}
	catch (System.Text.Json.JsonException je)
	{
		try { Console.WriteLine($"[ConfigLoad][JSON] Error parseando {relativeUrl}: {je.Message}"); } catch { }
	}
	catch (Exception ex)
	{
		try { Console.WriteLine($"[ConfigLoad][ERR] al cargar {relativeUrl}: {ex.Message}"); } catch { }
	}
}

static void ValidateSupabaseConfiguration(string supabaseUrl, string supabaseKey)
{
	if (string.IsNullOrWhiteSpace(supabaseUrl))
	{
		throw new InvalidOperationException("Falta la configuración obligatoria SupabaseUrl.");
	}

	if (!Uri.TryCreate(supabaseUrl, UriKind.Absolute, out _))
	{
		throw new InvalidOperationException("La configuración SupabaseUrl no es una URL válida.");
	}

	if (string.IsNullOrWhiteSpace(supabaseKey))
	{
		throw new InvalidOperationException("Falta la configuración obligatoria SupabaseAnonKey.");
	}
}

#if STANDALONE_WASM
// Solo activo en el build standalone para Azure Static Web Apps.
// En modo hosted (local + MAUI) el servidor registra los root components
// vía MapRazorComponents<App>() — añadirlos aquí también causaría conflicto.
builder.RootComponents.Add<ObservApp.Routes>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
#endif

// ── Licencia Syncfusion ──────────────────────────────────────────────────────
var syncfusionKey =
	builder.Configuration["SYNCFUSION_LICENSE_KEY"] ??
	builder.Configuration["SyncfusionLicenseKey"] ??
	string.Empty;

if (!string.IsNullOrEmpty(syncfusionKey))
{
	Syncfusion.Licensing.SyncfusionLicenseProvider.RegisterLicense(syncfusionKey);
}
else
{
	Console.WriteLine("[Startup][WARN] SyncfusionLicenseKey vacío; la UI de Syncfusion puede fallar en ejecución.");
}

builder.Services.AddSyncfusionBlazor();
builder.Services.AddLocalization();
builder.Services.AddSingleton<ILocalizationService, WebLocalizationService>();
builder.Services.AddSingleton<ISettingsService, WebSettingsService>();
builder.Services.AddSingleton<INavigationHistoryService, NavigationHistoryService>();
builder.Services.AddSingleton<IAppLifecycleService, WebClientAppLifecycleService>();
builder.Services.AddSingleton<IGeolocationService, WebGeolocationService>();
builder.Services.AddSingleton<IFavoriteLocationsService, WebFavoriteLocationsService>();
builder.Services.AddSingleton<ILocationEntriesService, SupabaseLocationEntriesService>();
builder.Services.AddScoped<ILocationDbFileCodec, SqlJsLocationDbFileCodec>();
builder.Services.AddScoped<IFileSaveService, WebFileSaveService>();
builder.Services.AddSingleton<IDsoCatalogProvider, DsoCatalogProvider>();
builder.Services.AddSingleton<IEquipmentCatalogProvider, EquipmentCatalogProvider>();
builder.Services.AddSingleton<IProfileService, SupabaseProfileService>();
builder.Services.AddSingleton<IEquipmentService, SupabaseEquipmentService>();
builder.Services.AddSingleton<IFilterSvgIconProvider, FilterSvgIconProvider>();
builder.Services.AddSingleton<ILocationStateService, LocationStateService>();
builder.Services.AddSingleton<IExternalLinkService, WebExternalLinkService>();
builder.Services.AddSingleton<ITextToSpeechService, WebTextToSpeechService>();
builder.Services.AddSingleton<IEclipseCalculatorService, EclipseCalculatorService>();
builder.Services.AddSingleton<IAumentosCalculatorService, AumentosCalculatorService>();
builder.Services.AddSingleton<IFovCalculatorService, FovCalculatorService>();
builder.Services.AddSingleton<IResolutionCalculatorService, ResolutionCalculatorService>();
builder.Services.AddSingleton<IPlateScaleCalculatorService, PlateScaleCalculatorService>();
builder.Services.AddSingleton<IObservationCalendarExportService, ObservationCalendarExportService>();
builder.Services.AddSingleton<IEclipseExposureCalculatorService, EclipseExposureCalculatorService>();
builder.Services.AddSingleton<ISolLunaCalculatorService, SolLunaCalculatorService>();
builder.Services.AddSingleton<IHomeAstronomyService, HomeAstronomyService>();
builder.Services.AddSingleton<IEfemeridesAstronomyService, EfemeridesAstronomyService>();
builder.Services.AddSingleton<IObservationSuggestionsService, ObservationSuggestionsService>();
builder.Services.AddSingleton<IPlaceSearchService, PlaceSearchService>();
builder.Services.AddSingleton<IAstronomyWeatherService, AstronomyWeatherService>();
builder.Services.AddSingleton<IEclipseAudioService, WebEclipseAudioService>();
builder.Services.AddSingleton<IEclipseNotificationService, WebEclipseNotificationService>();
builder.Services.AddSingleton<IVersionService, VersionService>();
builder.Services.AddSingleton<AppState>();

// ── Autenticación y persistencia con Supabase ────────────────────────────────
var supabaseUrl = (builder.Configuration["SupabaseUrl"] ?? string.Empty).Trim();
var supabaseKey = (builder.Configuration["SupabaseAnonKey"] ?? string.Empty).Trim();
ValidateSupabaseConfiguration(supabaseUrl, supabaseKey);

builder.Services.AddSingleton(sp =>
{
	var httpClientFactory = new WebAssemblyHttpClientFactory();
	var options = new SupabaseOptions
	{
		AutoRefreshToken = true,
		// La app no usa Realtime. Con true, InitializeAsync abre un websocket y, si
		// SupabaseUrl falta o es inválida, falla con
		// "Failed to start Websocket client ... net_WebSockets_Scheme" y bloquea el login.
		AutoConnectRealtime = false,
		SessionHandler = Supabase.Gotrue.SessionPersistence.Disabled,
		HttpClient = httpClientFactory.Create(),
		StorageClientOptions = new Supabase.Storage.ClientOptions
		{
			HttpRequestClient = httpClientFactory.Create(),
			HttpUploadClient = httpClientFactory.Create(),
			HttpDownloadClient = httpClientFactory.Create()
		}
	};

	return new Supabase.Client(supabaseUrl, supabaseKey, options);
});



builder.Services.AddSingleton<IAuthSessionStore, BrowserAuthSessionStore>();
builder.Services.AddSingleton<IAuthService, AuthService>();
builder.Services.AddSingleton<SupabaseService>();
builder.Services.AddSingleton<IObservationService>(
	sp => sp.GetRequiredService<SupabaseService>());
builder.Services.AddTransient<AuthViewModel>();
builder.Services.AddTransient<HistorialViewModel>();
builder.Services.AddTransient<HomeViewModel>();
builder.Services.AddTransient<EfemeridesViewModel>();
builder.Services.AddTransient<PrevisionViewModel>();

// ── IRssFeedService vía proxy SSR (evita CORS en WASM) ──────────────────────
builder.Services.AddHttpClient<IRssFeedService, WebRssFeedService>(client =>
{
	client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

// ── IArticleService: WP API vía proxy SSR + RSS vía proxy SSR ────────────────
// WpRestArticleProvider usa el proxy SSR (/api/wp-proxy) porque en WASM el
// navegador bloquea User-Agent como "forbidden header", lo que hace que el
// WAF de Tubkala devuelva HTML en lugar de JSON.
// RssFeedArticleProvider usa WebRssFeedService que ya enruta por /api/rss-proxy.
builder.Services.AddHttpClient("ProxyHttp", client =>
{
	client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

builder.Services.AddHttpClient("WeatherProxy", client =>
{
	client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
});

builder.Services.AddHttpClient("PlaceSearch", client =>
{
	client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<IArticleService>(sp =>
{
	var httpFactory = sp.GetRequiredService<IHttpClientFactory>();
	var proxyHttp = httpFactory.CreateClient("ProxyHttp");
	var rss = (RssFeedService)sp.GetRequiredService<IRssFeedService>();

	// proxyBaseUrl = BaseAddress del propio host WASM (que es el servidor SSR)
	// → las peticiones /api/wp-proxy las resuelve el servidor SSR
	var wpProvider = new WpRestArticleProvider(proxyHttp,
		sp.GetRequiredService<IStringLocalizer<ObservApp.Resources.Strings.App>>(),
		baseUrl: TubkalaSource.BaseUrl,
		sourceName: TubkalaSource.SourceName,
		languageCode: TubkalaSource.LanguageCode,
		proxyBaseUrl: builder.HostEnvironment.BaseAddress.TrimEnd('/'),
		categorySlugs: TubkalaSource.CategorySlugs);

	var rssProviders = RssCatalog.Sources
		.Select(entry => new RssFeedArticleProvider(rss, entry.Source, languageCode: entry.LanguageCode))
		.ToArray();

	return new ArticleService(wpProvider, rssProviders);
});

var host = builder.Build();

var settingsService = host.Services.GetRequiredService<ISettingsService>();
if (settingsService is WebSettingsService webSettings)
	await webSettings.InitializeAsync();

var savedLang = settingsService.GetLanguage();
var culture = new CultureInfo(savedLang);
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

await host.RunAsync();

static void RegisterGlobalExceptionHooks()
{
    AppDomain.CurrentDomain.UnhandledException += (_, args) =>
    {
        try { Console.WriteLine($"[UnhandledException] {args.ExceptionObject}"); } catch { }
    };

    TaskScheduler.UnobservedTaskException += (_, args) =>
    {
        try { Console.WriteLine($"[UnobservedTaskException] {args.Exception}"); } catch { }
        args.SetObserved();
    };
}
