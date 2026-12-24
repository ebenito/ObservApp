# ObservApp — Contexto para asistentes (Claude / Copilot)

> Fuente de verdad del proyecto. Leer antes de responder, junto con `CLAUDE.md` y `.github/copilot-instructions.md`.
> Última actualización: 24 de diciembre de 2026 (release v1.7.5: .NET 11, GitVersion 7, caché de la web).

---

## 1. Qué es ObservApp

App de astronomía multiplataforma con calculadoras, efemérides, catálogo DSO, previsión meteorológica astronómica, lector de noticias, gestión de ubicaciones, perfil con equipo y registro de sesiones de observación con cuenta de usuario. Cubre Android, Windows y web, y toda la UI se comparte desde `ObservApp.Shared` (Razor Class Library).

Desarrollador único: Esteban. Idioma de trabajo: español. Co-desarrollo con GitHub Copilot y Claude Code en Visual Studio 2026.

---

## 2. Stack real

| Capa | Tecnología |
|---|---|
| App nativa (Windows + Android) | .NET MAUI Blazor Hybrid (.NET 11, MAUI 11.0.20) — proyecto `ObservApp` |
| App web | Blazor WASM — `ObservApp.Web.Client` (lo que se publica) + `ObservApp.Web` (host ASP.NET Core solo para desarrollo) |
| UI compartida | Razor Class Library — `ObservApp.Shared` (TFMs: `net11.0-android`, `net11.0-windows10.0.26100.0`, `net11.0`) |
| Componentes UI | Syncfusion Blazor 36.1 (Community License) |
| MVVM | CommunityToolkit.Mvvm 8.4 |
| Nativo MAUI | CommunityToolkit.Maui 18 (FileSaver), Plugin.Maui.Audio 5.1 |
| Mapas | Leaflet 1.9.4 local (`Shared/wwwroot/lib/leaflet`) vía JSInterop |
| SQLite en el cliente | sql.js (`Shared/wwwroot/lib/sqljs`, carga perezosa) |
| Astronomía offline | CosineKitty.AstronomyEngine 2.1.19 |
| Meteorología | Open-Meteo (Forecast y Elevation) + 7Timer! ASTRO |
| Localización | IStringLocalizer + .resx — **8 idiomas**: es, en, fr, de, it, pt, ru, ar (~860 claves cada uno) |
| Backend | Supabase C# 8.19 (Auth por email con OTP, PostgreSQL con RLS). Realtime **desactivado** |
| Despliegue web | Azure Static Web Apps, plan **Free** (límite 250 MB), WASM standalone + Azure Functions (`api/`, Node.js 22) |
| CI/CD | GitHub Actions: `build.yml` (tests, APK, MSIX, web) y `azure-static-web-apps-*.yml` (deploy y previews de PR) |
| Versionado | GitVersion 7.0.2 por tags `vX.Y.Z` (`gitversion.yml` en formato v7, `Directory.Build.props`) |
| Tests | xUnit v3 sobre Microsoft Testing Platform, NetArchTest + Mono.Cecil (arquitectura), `npm test` en `api/` |
| Licencia | PolyForm Noncommercial 1.0.0 (`LICENSE.md`) |

SDK fijado en `global.json`: 11.0.100, `rollForward: latestFeature`, sin prereleases.

---

## 3. Estructura real de la solución

```
ObservApp/                          # Host MAUI
├── MauiProgram.cs                  # DI completo. Supabase Client singleton, AutoConnectRealtime=false
├── App.xaml.cs                     # Cierre limpio en Windows (Application.Current.Exit)
├── Platforms/Windows/Package.appxmanifest   # Version="0.0.0.0": MAUI la rellena desde ApplicationDisplayVersion
├── appsettings.json (+ appsettings.Local.json en .gitignore, EmbeddedResource)
└── Services/                       # Maui*: Settings, Geolocation, FavoriteLocations, AuthSessionStore, AppLifecycle,
                                    # EclipseAudio, EclipseNotification, TextToSpeech, ExternalLink, FileSave; LocalizationService

ObservApp.Shared/
├── Routes.razor                    # Router multi-ensamblado (AdditionalAssemblies)
├── Components/                     # AuthGuard, BackButton, ClickableDiv, ForecastMetricTooltip, HomeProfileCard,
│                                   # LocationPicker, MyEquipmentPicker, ObsMap, UserAvatar
├── Layout/MainLayout.razor         # AppBar + SfSidebar. Restaura la sesión en segundo plano tras el primer render
├── Pages/                          # Una carpeta por sección (ver §4)
├── Models/                         # ObservationSession (BaseModel Postgrest), FavoriteLocation, equipo, PageModels/…
├── Services/<Área>/                # Interfaces + implementaciones compartidas, por carpetas: Astronomia (incluye
│                                   # AstronomyWeatherService), Autenticacion (AuthService), Calculadoras/<Nombre>,
│                                   # Observaciones (SupabaseService), UbicacionesRegistradas (LocationEntrySync,
│                                   # SqlJsLocationDbFileCodec), Equipo, NoticiasRSS, Articulos, Voz, Archivos, Mapas…
├── State/AppState.cs               # Singleton. CurrentUser, OnAuthChanged, OnThemeChanged
├── ViewModels/                     # BaseViewModel, AuthViewModel, HomeViewModel, EfemeridesViewModel,
│                                   # HistorialViewModel, PrevisionViewModel
├── Formatters/                     # EfemeridesUiFormatter, HomeUiFormatter…
├── Resources/                      # Strings/App.*.resx (8 idiomas), dso-catalog.json y equipment-catalog.json embebidos
└── wwwroot/                        # app.css (tokens --obs-*), geolocation.js, leaflet-map.js, location-db.js,
                                    # eclipse-audio.js, efemerides-*.js, loading-texts.js, sounds/, avatars/, lib/

ObservApp.Web/                      # Host ASP.NET Core SOLO para desarrollo local
├── Program.cs                      # /api/client-config (SupabaseUrl, AnonKey, SyncfusionLicenseKey), /api/rss-proxy, /api/wp-proxy
└── Services/Ssr*.cs                # Stubs no-op (AddScoped)

ObservApp.Web.Client/               # Blazor WASM
├── Program.cs                      # #if STANDALONE_WASM: appsettings.Local.json; si no, /api/client-config
├── wwwroot/index.html              # importmap (OverrideHtmlAssetPlaceholders) + blazor.webassembly.js?v=net11
├── wwwroot/staticwebapp.config.json
└── Services/Web*.cs, BrowserAuthSessionStore.cs (localStorage), WebAssemblyHttpClientFactory.cs

ObservApp.Shared.Tests/             # ~370 tests: Services, Formatters, ViewModels, Resources, Architecture
api/                                # Azure Functions rss-proxy y wp-proxy (equivalentes a ObservApp.Web/Program.cs)
supabase/migrations/                # Esquema real (ver §5)
```

**Regla cardinal:** `ObservApp.Shared` solo depende de abstracciones. Cero APIs nativas de MAUI o del navegador en componentes Razor, y nada de `new HttpClient(` (usar `IHttpClientFactory`). Los tests de `Architecture/` lo hacen cumplir. MAUI registra `AddSingleton`; el host SSR registra stubs `AddScoped`.

---

## 4. Rutas reales

| Ruta | Página | Notas |
|---|---|---|
| `/` | Home.razor | Datos de AstronomyEngine (Madrid como fallback) y `<HomeProfileCard>` |
| `/efemerides` | Efemerides.razor | Planetas, eventos, noche, DSO con filtros Syncfusion y visibilidad nocturna |
| `/prevision` | PrevisionAstronomica.razor | Open-Meteo horario + seeing/transparencia de 7Timer, fallback estimado, caché 60 min |
| `/mapa` | Mapa.razor | `<ObsMap>` con favoritas y registros `location_entries`. Capas OSM (por defecto), Google y OpenTopoMap. Importa/exporta `Ubicaciones.db` de TiempoUbicacionApp con sql.js |
| `/configuracion/ubicaciones` | GestionUbicaciones.razor | Favoritas en local + `favorite_locations` + fila en `location_entries` (`is_favorite`, `favorite_id`) |
| `/calculadoras` | Calculadoras.razor | Hub, las 7 tarjetas disponibles |
| `/calculadoras/soluna` | CalculadoraSolLuna.razor | |
| `/calculadoras/eclipse-solar` | CalculadoraTiemposEclipse.razor | Contactos C1–C4, avisos sonoros y por voz, simulación |
| `/calculadoras/eclipse` | CalculadoraEclipse.razor | Exposición (fórmula NASA Q) |
| `/calculadoras/fov` | CalculadoraFOV.razor | `<MyEquipmentPicker>` |
| `/calculadoras/aumentos` | CalculadoraAumentos.razor | `<MyEquipmentPicker>` |
| `/calculadoras/resolucion` | CalculadoraResolucion.razor | Rayleigh y Dawes |
| `/calculadoras/escala-placa` | CalculadoraEscalaPlaca.razor | arcsec/px y campo total |
| `/senales` | Senales.razor | Noticias WP + RSS vía proxy (`/api/*`), TTS |
| `/planificacion`, `/planificacion/{SessionId}` | Planificacion.razor | **Privada** (AuthGuard). Ubicación desde `location_entries` (favoritas primero); al guardar añade la ubicación (`source='planner'`) salvo que haya otra a < 30 m (`LocationEntrySync`) |
| `/historial` | Historial.razor | **Privada** (AuthGuard). Abre cada sesión en Planificación |
| `/perfil` | Perfil.razor | **Privada** (AuthGuard). Nick, avatar (`AvatarCatalog`), telescopios, oculares (n:m) y cámaras |
| `/login`, `/confirm-otp`, `/reset-password` | Login, ConfirmOtp, ResetPassword | Registro y recuperación de contraseña por código OTP |
| `/configuracion`, `/about`, `/not-found` | | |

Activar una calculadora nueva: su tarjeta en `Calculadoras.razor` pasa de `calchub-card--soon` a `calchub-card--available` con `href`. No añadir entradas al menú lateral.

---

## 5. Autenticación y datos

- `AuthService` envuelve `Supabase.Client`: registro, login, verificación OTP, recuperación de contraseña por OTP (plantilla "Reset Password" de Supabase con `{{ .Token }}`), logout y `TryRestoreSessionAsync` (timeout interno de 8 s). La contraseña nunca se persiste.
- Sesión en `IAuthSessionStore`: `BrowserAuthSessionStore` (localStorage) en WASM y `MauiAuthSessionStore` en MAUI.
- Restauración automática: `MainLayout` la lanza en segundo plano tras el primer render y `AuthGuard` la intenta antes de redirigir a `/login` (sin `forceLoad`).
- Tablas (todas con RLS por `auth.uid()`): `observation_sessions`, `favorite_locations`, `location_entries`, `profiles`, `user_telescopes`, `user_eyepieces`, `user_cameras`, `user_telescope_eyepieces`.
- **Toda tabla nueva necesita `GRANT` explícito a `authenticated` además de las políticas RLS**; sin él, error 42501.
- Errores de servicios: claves localizadas `Auth_Error_*`, `Gps_Error_*`, `Articles_Error_*`, `Rss_Error_*`, `Obs_Error_*` en `LastError`, nunca texto literal.
- Configuración (`SupabaseUrl`, `SupabaseAnonKey`, `SyncfusionLicenseKey`):
  - MAUI: `ObservApp/appsettings.Local.json` embebido (CI lo genera desde secretos).
  - Web en desarrollo: `ObservApp.Web/appsettings.Local.json`, servido por `/api/client-config`.
  - Web publicada: CI escribe `ObservApp.Web.Client/wwwroot/appsettings.Local.json` desde los secretos `SUPABASE_URL`, `SUPABASE_ANON_KEY` y `SYNCFUSION_LICENSE_KEY`.
  - **Nunca** commitear claves (todos los `appsettings.Local.json` están en `.gitignore`).

---

## 6. CI/CD

- `build.yml` (push y PR a `master`/`develop`): `test-shared` y `test-api` primero; luego `build-android` y `build-windows` en `windows-latest` (workload maui, Java 17) y `build-web` en `ubuntu-latest`. Puerta de calidad: `-warnaserror:CS0618,CS8602` en Shared. Artefactos: APK, MSIX sin firmar y web.
- Windows: usar siempre **`-p:RuntimeIdentifierOverride=win-x64`**, nunca `-p:RuntimeIdentifier` (como propiedad global contamina el TFM Android de Shared y da NU1102). Los perfiles `MSIX-win-x64/x86.pubxml` también usan `RuntimeIdentifierOverride`. El build Release va **sin** `--no-restore`.
- Azure SWA: publish standalone con `-p:DefineConstants=STANDALONE_WASM`; se borran los `.gz` y todos los temas Syncfusion salvo `material3-dark.css` (~65 MB finales; el plan Free admite 250 MB). Cada PR crea un entorno de preview y `close_pull_request_job` lo borra al cerrarla (el plan Free solo admite 3).
- Sin servidor en SWA: `/api/rss-proxy` y `/api/wp-proxy` son Azure Functions en `api/` (`api_location: "api"`). Replican `ObservApp.Web/Program.cs`: cambiar los dos a la vez.
- `staticwebapp.config.json`:
  - `Referrer-Policy: strict-origin-when-cross-origin` (SWA envía `same-origin` por defecto y OSM devuelve 403 a las teselas sin `Referer`).
  - `/_framework/*` con caché de un año `immutable`, salvo `blazor.webassembly.js`, que va con `no-cache` porque en hosting estático no lleva hash. `dotnet.js` y el runtime se cargan con nombre con hash vía importmap. No volver a poner `immutable` a ficheros sin hash: los navegadores se quedarían con la versión anterior.
- Web publicada: https://delightful-wave-0727d6003.7.azurestaticapps.net/ (se despliega en cada push a `develop` y `master`).

### Versionado y releases

- GitVersion exporta a `GITHUB_ENV`: SEMVER, FULLSEMVER, INFORMATIONALVERSION, MAJOR, MINOR, MAJORMINORPATCH, que consume `Directory.Build.props`. En local calcula lo mismo `GitVersion.MsBuild` (excluido con `GITHUB_ACTIONS=true`); un target lo ejecuta antes de generar los manifiestos de Android y MSIX. El valor de reserva (sin repo git) se mantiene alineado con el último tag.
- CLI v7: `dotnet-gitversion --output json --no-fetch` (la sintaxis `/output` de v6 ya no vale). `DO_NOT_TRACK=1` desactiva su telemetría.
- Tags válidos: `vX.Y.Z` (se ignoran `v.1.3.4` o `v1.3.3.1`).
- Release: PR `develop` → `master`, tag en el merge commit, `gh release create vX.Y.Z --generate-notes` y `git merge --ff-only origin/master` en `develop`. **El fast-forward es obligatorio tras cada PR a `master`**, no solo en releases.
- `gh` tiene dos cuentas: usar `ebenito` (admin).
- Ramas: `master` (estable), `develop` (trabajo). Cada push lanza la CI completa: agrupar commits y pedir OK a Esteban antes de hacer push.

---

## 7. Patrones y lecciones vigentes

| Tema | Regla |
|---|---|
| i18n | Toda clave nueva **a la vez en los 8 idiomas**, cada uno con su término propio. `LocalizationResourcesTests` falla si algún idioma tiene claves de más o de menos, o valores vacíos. `@inject IStringLocalizer<App> L` → `@L["clave"]`. Nunca texto visible hardcodeado |
| Efemérides | Prefijo `Eph_` en claves; `Observer` con altitud en **metros** |
| Blazor | Nunca `@bind` + `@oninput` en el mismo elemento; `ChangeEventArgs` totalmente calificado (choca con Syncfusion); no usar `<form>`; elementos interactivos accesibles por teclado con `<ClickableDiv>` |
| Analizadores | Sin avisos BL0012/BL0016: no llamar a `StateHasChanged` en handlers de evento (Blazor ya renderiza), y capturar `JSException` en llamadas JS salvo que el llamador ya lo haga |
| SVG | `CultureInfo.InvariantCulture` en todos los numéricos; en MAUI WebView pregenerar como string e inyectar con `MarkupString` |
| JS | Nada de `eval`; funciones con contrato en `window.observApp`; `eclipse-audio.js` duplicado en Shared y Web.Client (mantener en sync) |
| JSInterop | `CancellationToken` como parámetro de la sobrecarga, no como argumento posicional |
| Luna | `Astronomy.MoonPhase()` para nombre, emoji y edad; `phasefraction` solo para el % de iluminación |
| Eclipses | Magnitud y gamma topocéntricas; en eclipses centrales magnitud = rLuna/rSol (convenio NASA). `new AstroTime(y,m,d,h,m,s)` es **UTC** |
| Calculadoras | Lógica en `Services/Calculadoras/<Nombre>/` (Aumentos, Eclipses, EscalaPlaca, ExposicionEclipse, FOV, Resolucion, SolLuna) con tests; la página solo presenta |
| ViewModels | `Transient`; `AppState` `Singleton`; `AppState.OnStateChanged` está **obsoleto**, usar `OnAuthChanged`/`OnThemeChanged` |
| CSS | Tokens `--obs-*` en `ObservApp.Shared/wwwroot/app.css`; tema Syncfusion `material3-dark.css` |
| Windows | Cierre con `Microsoft.UI.Xaml.Application.Current?.Exit()`, nunca `Environment.Exit` |
| NuGet | `GitVersion.MsBuild` solo en `Directory.Build.props`; si el gestor de NuGet de VS añade `PackageReference Update` en un `.csproj`, quitarlo |

---

## 8. Backlog

| Prioridad | Tarea |
|---|---|
| 🟡 | Notificaciones push en MAUI para los avisos de eclipse con la app minimizada; exportar a ICS |
| 🟡 | Mapa: chinchetas de las sesiones del historial y capa de contaminación lumínica |
| 🟢 | Más tests de ViewModels (los servicios de cálculo ya tienen tests) |
| 🟢 | Reducir `_framework` (acotar los datos ICU a los 8 idiomas) |
| 🟢 | Tema claro (`AppState.OnThemeChanged` ya existe; faltan los tokens CSS) |
| 🟢 | Exportar o compartir una sesión de observación |
