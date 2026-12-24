# 🔭 ObservApp

**Aplicación multiplataforma para astrofotografía y observación astronómica visual**, construida con **.NET 11**, **.NET MAUI** y **Blazor WebAssembly**.

Funciona como app nativa en Android y Windows y como aplicación web en el navegador. Las tres comparten las mismas páginas, componentes y lógica, que viven en un proyecto común. Lo específico de cada plataforma (GPS, almacenamiento, voz, ficheros) queda detrás de interfaces que cada host implementa a su manera.

**Web publicada:** <https://delightful-wave-0727d6003.7.azurestaticapps.net/>

---

## ✨ Funcionalidades

| Módulo | Ruta | Descripción |
|---|---|---|
| 🏠 **Inicio** | `/` | Panel de bienvenida, tarjeta de perfil y accesos rápidos |
| 🌌 **Efemérides** | `/efemerides` | Planetas, Luna, catálogo de cielo profundo y próximos eclipses |
| 🧮 **Calculadoras** | `/calculadoras` | Siete herramientas de cálculo astronómico (ver abajo) |
| 📅 **Planificación** | `/planificacion` | Preparar o registrar una sesión: ubicación, objetos visibles y previsión 🔒 |
| 🌦️ **Previsión astronómica** | `/prevision` | Pronóstico horario de Open-Meteo con seeing y transparencia de 7Timer |
| 🗺️ **Mapa** | `/mapa` | Ubicaciones favoritas y registradas en un mapa Leaflet, con importación y exportación |
| 📂 **Historial** | `/historial` | Sesiones anteriores, que se abren directamente en Planificación para editarlas 🔒 |
| 📡 **Señales** | `/senales` | Noticias de astronomía (WordPress y RSS) con lectura en voz alta |
| 👤 **Perfil** | `/perfil` | Nick, avatar y equipo propio: telescopios, oculares y cámaras 🔒 |
| ⚙️ **Configuración** | `/configuracion` | Idioma, preferencias y gestión de ubicaciones favoritas |
| 🔐 **Cuenta** | `/login` | Registro, confirmación por código y recuperación de contraseña |

🔒 Requiere iniciar sesión.

### 🧮 Calculadoras

- **Sol y Luna:** salida, puesta y tránsito, crepúsculos, fases lunares y eventos del año.
- **Tiempos de eclipse solar:** contactos, fases y duración, con avisos sonoros y por voz en cada evento.
- **Exposición para eclipses:** tiempos de exposición por fase con la fórmula Q de la NASA.
- **Campo visual (FOV):** campo real y aparente de cada combinación de telescopio y ocular.
- **Aumentos y pupila de salida:** aumento útil según el equipo.
- **Límite de resolución:** criterios de Rayleigh y Dawes.
- **Escala de placa:** segundos de arco por píxel y campo total de un equipo de astrofotografía.

Las calculadoras de óptica rellenan los datos desde el equipo guardado en el perfil (selector *Mi equipo*).

### 🌌 Efemérides

- **Planetas:** altitud, azimut, distancia, brillo e iluminación para cualquier fecha y lugar.
- **Luna:** fase, iluminación, posición y distancia.
- **Cielo profundo:** catálogo de 94 objetos (galaxias, nebulosas y cúmulos) en `ObservApp.Shared/Resources/dso-catalog.json`, con búsqueda por nombre, tipo y magnitud, visibilidad durante la noche e imagen ampliable.
- **Eclipses:** aviso del próximo eclipse visible desde la ubicación.

Todos los cálculos se hacen en local con CosineKitty.AstronomyEngine, sin conexión.

### 🗺️ Ubicaciones y mapa

- Ubicaciones favoritas con mapa interactivo, búsqueda de lugares en Nominatim (OpenStreetMap), altitud automática con Open-Meteo Elevation y GPS.
- El Mapa muestra las favoritas junto a los registros de ubicación (`location_entries`) y permite importar y exportar la base de datos `Ubicaciones.db` de TiempoUbicacionApp. El fichero SQLite se lee y escribe en el propio dispositivo con sql.js.
- Capas OpenStreetMap, Google y OpenTopoMap, sin claves de API.

### 📅 Planificación y sesiones

- Ubicación desde favoritas y registros (las favoritas primero), búsqueda por nombre, mapa o GPS. Al guardar, la ubicación se añade a los registros salvo que ya haya otra a menos de 30 m.
- Sugerencias de objetos visibles para la fecha, la hora y la ventana de observación, que se marcan con un check. El texto cambia según la sesión esté en el pasado (observados) o en el futuro (planificados).
- Alta manual de objetos con nombre, tipo, constelación, ocular, aumentos, valoración y notas.
- Previsión de la ventana de la sesión con nubes, precipitación, viento, rocío y calidad óptica. Seeing y transparencia se autocompletan sin pisar lo que hayas editado a mano.

### 🌦️ Previsión astronómica

La página `/prevision` combina dos fuentes:

- **Open-Meteo Forecast (horaria):** nubosidad total y por capas, temperatura, humedad, punto de rocío, precipitación, viento, rachas y corriente en chorro.
- **7Timer! ASTRO (bloques de 3 h):** seeing, transparencia y `lifted_index`, alineados en UTC con las horas de Open-Meteo.

Si 7Timer no da seeing o transparencia para una hora, se muestra una estimación calculada con Open-Meteo, en otro color y explicada en la leyenda. El seeing se expresa en segundos de arco y la transparencia en magnitudes perdidas, con indicadores de aptitud para planetaria y estrellas dobles y para cielo profundo. Las consultas se guardan 60 minutos en caché por coordenadas redondeadas.

---

## 🏗️ Arquitectura

```
ObservApp/
├── ObservApp/                # Host .NET MAUI Blazor Hybrid: Android y Windows
├── ObservApp.Shared/         # Razor Class Library: páginas, componentes, servicios, modelos, i18n
├── ObservApp.Web.Client/     # Cliente Blazor WebAssembly (lo que se publica en Azure)
├── ObservApp.Web/            # Host ASP.NET Core para desarrollo local (SSR + proxys /api)
├── ObservApp.Shared.Tests/   # Tests xUnit v3, incluidos los de arquitectura
├── api/                      # Azure Functions (Node.js 22) de la web publicada
└── supabase/migrations/      # Esquema de la base de datos
```

### Cómo se reparte el trabajo

- **Todo lo visible está en `ObservApp.Shared`.** Páginas, componentes, ViewModels y servicios multiplataforma se escriben una vez y los usan MAUI y la web.
- **Lo nativo va detrás de interfaces.** `ObservApp.Shared` solo conoce interfaces (`ISettingsService`, `IGeolocationService`, `ILocalizationService`, `ITextToSpeechService`, `IFileSaveService`, `IExternalLinkService`…) y cada host registra su implementación:
  - **MAUI:** `Maui*` (Preferences, Geolocation, TextToSpeech y FileSaver de CommunityToolkit.Maui).
  - **Web:** `Web*` (localStorage, Geolocation API y Speech Synthesis del navegador, vía JSInterop).
  - **Servidor de desarrollo:** `Ssr*`, stubs sin acceso a APIs del dispositivo.
- **Los tests de arquitectura lo hacen cumplir.** Fallan si `ObservApp.Shared` referencia MAUI o si aparece un `new HttpClient(` (hay que usar `IHttpClientFactory`).
- **MVVM con CommunityToolkit.Mvvm.** ViewModels con source generators (`HomeViewModel`, `EfemeridesViewModel`, `HistorialViewModel`, `PrevisionViewModel`, `AuthViewModel`) sobre `BaseViewModel`. El estado global está en `AppState` y la ubicación activa en `LocationState`.
- **Los cálculos astronómicos viven en servicios con tests**, nunca en componentes ni ViewModels.

### La web en producción

La web publicada es el cliente WebAssembly sin servidor .NET: se compila con `STANDALONE_WASM` y se despliega en **Azure Static Web Apps** (plan Free, límite de 250 MB). Los proxys `/api/rss-proxy` y `/api/wp-proxy`, que en local sirve `ObservApp.Web`, en producción son Azure Functions de la carpeta `api/`. Si cambias uno, cambia el otro.

---

## 🌍 Idiomas

| Código | Idioma |
|---|---|
| `es` | Español (predeterminado) |
| `en` | English |
| `fr` | Français |
| `de` | Deutsch |
| `it` | Italiano |
| `pt` | Português (Brasil) |
| `ru` | Русский |
| `ar` | العربية |

Los textos están en `ObservApp.Shared/Resources/Strings/App.*.resx` y toda clave nueva se añade a los ocho a la vez. El idioma elegido se guarda en `localStorage` en la web y en las preferencias del dispositivo en MAUI.

---

## 🛠️ Stack tecnológico

| Tecnología | Versión | Uso |
|---|---|---|
| **.NET** | 11 | Framework base |
| **.NET MAUI Blazor Hybrid** | 11.0 | App nativa Android y Windows |
| **Blazor WebAssembly** | 11.0 | App web |
| **CommunityToolkit.Mvvm** | 8.4 | ViewModels con source generators |
| **CommunityToolkit.Maui** | 18.0 | Guardado de ficheros y utilidades nativas |
| **Plugin.Maui.Audio** | 5.1 | Avisos sonoros del eclipse en MAUI |
| **Syncfusion Blazor** | 36.1 | Componentes de UI (navegación, botones, entradas, desplegables) |
| **CosineKitty.AstronomyEngine** | 2.1 | Cálculos astronómicos sin conexión |
| **Supabase (C#)** | 8.19 | Autenticación y base de datos PostgreSQL |
| **Leaflet** | 1.9.4 | Mapas (incluido en el proyecto, sin CDN) |
| **sql.js** | — | Lectura y escritura de `Ubicaciones.db` en el dispositivo |
| **Open-Meteo** | API pública | Previsión horaria y altitud |
| **7Timer! ASTRO** | API pública | Seeing y transparencia |
| **Nominatim** | API pública | Búsqueda de lugares |
| **Azure Functions** | Node.js 22 | Proxys de la web publicada |
| **xUnit v3 + NetArchTest** | 4.0 / 1.3 | Tests unitarios y de arquitectura |
| **GitVersion** | 7.0 | Versión calculada a partir de los tags Git |

---

## 🔐 Autenticación y base de datos

ObservApp usa **Supabase** para las cuentas y para guardar los datos del usuario.

- **Cuenta:** registro con email y contraseña, confirmación con código de un solo uso (`/confirm-otp`) y recuperación de contraseña también por código (`/reset-password`). La contraseña no se guarda en el dispositivo.
- **Seguridad:** cada tabla tiene RLS para que cada usuario vea solo sus filas, y `GRANT` explícito al rol `authenticated`.
- **Sin Realtime:** el cliente se crea siempre con `AutoConnectRealtime = false`.

### Tablas

| Tabla | Contenido |
|---|---|
| `observation_sessions` | Sesiones de observación: fecha, ubicación, seeing, transparencia y objetos (`targets` en JSONB) |
| `favorite_locations` | Ubicaciones favoritas |
| `location_entries` | Registro de ubicaciones (importadas de `Ubicaciones.db`, del planificador o enlazadas a una favorita) |
| `profiles` | Nick y avatar |
| `user_telescopes`, `user_eyepieces`, `user_cameras` | Equipo del usuario |
| `user_telescope_eyepieces` | Qué oculares se usan con qué telescopio (n:m) |

El esquema completo está en `supabase/migrations/` y la guía de puesta en marcha en [Documentacion/Supabase/QUICK_START.md](Documentacion/Supabase/QUICK_START.md).

### Uso desde código

```csharp
@inject IObservationService ObservationService
@inject IFavoriteLocationsService FavoriteLocationsService

// Sesiones del usuario autenticado
List<ObservationSession> sessions = await ObservationService.GetAllAsync();

// Crear o actualizar una sesión (false si falla; el motivo queda en LastError, ya traducido)
bool ok = await ObservationService.SaveAsync(session);

// Guardar una ubicación favorita
await FavoriteLocationsService.SaveFavoriteLocationAsync(location);
```

---

## 🚀 Ejecución en local

### Requisitos

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Visual Studio 2026](https://visualstudio.microsoft.com/) con las cargas de trabajo **.NET MAUI** y **ASP.NET y desarrollo web**
- Android SDK (API 24 o superior) para compilar la versión Android

### Credenciales

Crea un `appsettings.Local.json` con esta plantilla en:

- `ObservApp/appsettings.Local.json` para MAUI (se embebe en la app).
- `ObservApp.Web/appsettings.Local.json` para la web en local (el host se lo pasa al cliente WebAssembly por `/api/client-config`).

```json
{
  "SupabaseUrl": "https://tu-proyecto.supabase.co",
  "SupabaseAnonKey": "tu-clave-anonima",
  "SyncfusionLicenseKey": "tu-clave-syncfusion"
}
```

La URL y la clave anónima están en el panel de Supabase, en *Project Settings → API*. La licencia de Syncfusion se obtiene en [syncfusion.com](https://www.syncfusion.com/products/licenses) (hay licencia community). Estos ficheros están en `.gitignore`. En CI se generan a partir de los secretos `SUPABASE_URL`, `SUPABASE_ANON_KEY` y `SYNCFUSION_LICENSE_KEY` del repositorio, y para la web publicada se escriben en `ObservApp.Web.Client/wwwroot/appsettings.Local.json`.

### Arrancar

**Web.** El proyecto de inicio es siempre **`ObservApp.Web`**, no `ObservApp.Web.Client` (el navegador descarga el cliente solo):

```powershell
.\start-web.ps1                                   # o start-web.bat
# o bien
cd ObservApp.Web; dotnet watch run --launch-profile https
```

Se abre en `https://localhost:7294`.

**MAUI.** En Visual Studio, abre `ObservApp.slnx`, elige `ObservApp` como proyecto de inicio y un destino (*Windows Machine*, emulador o dispositivo Android) y pulsa F5. Desde la línea de comandos:

```powershell
dotnet build ObservApp/ObservApp.csproj -f net11.0-android
dotnet build ObservApp/ObservApp.csproj -f net11.0-windows10.0.26100.0 -p:RuntimeIdentifierOverride=win-x64
```

Para Windows usa siempre `RuntimeIdentifierOverride`, nunca `RuntimeIdentifier`, que se aplicaría también al TFM de Android y rompe el restore.

---

## 🧪 Tests

```powershell
dotnet test --project ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj   # tests de Shared
cd api; npm test                                                            # tests de las Azure Functions
```

`ObservApp.Shared.Tests` tiene unos 370 tests (cálculos astronómicos, servicios, formateadores y reglas de arquitectura). El test de integración con Supabase se salta si no están definidas sus variables de entorno.

---

## ⚙️ CI/CD

| Workflow | Cuándo | Qué hace |
|---|---|---|
| `build.yml` | Push y PR a `develop` y `master` | Tests, puerta de calidad (`CS0618`, `CS8602` como error), APK de Android, MSIX de Windows y build de la web |
| `azure-static-web-apps-*.yml` | Push y PR a `develop` y `master` | Publica la web en Azure Static Web Apps. Cada PR tiene su entorno de previsualización, que se borra al cerrarla |

---

## 📦 Versionado con GitVersion

La versión sale **solo de los tags Git** `vX.Y.Z`. Nadie la escribe a mano: GitVersion la calcula a partir del último tag alcanzable desde la rama.

| Dónde | Quién la calcula | Resultado |
|---|---|---|
| Visual Studio / `dotnet build` | `GitVersion.MsBuild` (desde `Directory.Build.props`) | La misma versión que en CI, en cada compilación |
| GitHub Actions | `dotnet-gitversion`, exportado como variables `GITVERSION_*` | Se inyecta en el APK, el MSIX y la web |
| Sin repositorio git (un zip del código) | Valor de reserva en `Directory.Build.props` | Hay que mantenerlo alineado con el último tag |

Reglas de `gitversion.yml` (formato v7):

- **`master`:** el commit con tag lleva esa versión exacta y los commits posteriores suben el **patch**.
- **`develop`:** mantiene la versión del último tag, sin incrementarla.
- **Otras ramas:** patch siguiente con el nombre de la rama como sufijo (`1.7.1-mi-rama.1`).
- Solo cuentan los tags con formato **`v` + tres números** (`v1.7.5`). `v.1.3.4` o `v1.3.3.1` se ignoran.

La versión visible en Android (`versionName`) y en el MSIX sale de `ApplicationDisplayVersion`, que toma el `MajorMinorPatch` de GitVersion. `Package.appxmanifest` lleva `Version="0.0.0.0"` a propósito, porque lo rellena MAUI. Si el asistente de empaquetado de Visual Studio lo cambia, hay que revertirlo.

### Publicar una release

```powershell
# 1. Fusionar develop en master con un PR y situarse en el merge commit
git checkout master; git pull

# 2. Crear el tag y la release (el tag define la versión)
git tag v1.7.5
git push origin v1.7.5
gh release create v1.7.5 --generate-notes

# 3. Igualar develop con master (obligatorio tras cada PR develop → master)
git checkout develop; git merge --ff-only origin/master; git push
```

Para ver la versión actual: `.\Get-Version.ps1` (necesita `dotnet tool install -g GitVersion.Tool`). La migración de GitVersion 6 a 7 está documentada en [Documentacion/Guias/guia-actualizar-gitversion-7.md](Documentacion/Guias/guia-actualizar-gitversion-7.md).

---

## 📱 Plataformas

| Plataforma | Versión mínima |
|---|---|
| Android | 7.0 (API 24) |
| Windows | Windows 10 1809 (build 17763) |
| Web | Navegador actual con WebAssembly |

---

## 📁 Estructura de `ObservApp.Shared`

```
ObservApp.Shared/
├── Components/         # Componentes reutilizables (ObsMap, ClickableDiv, MyEquipmentPicker, AuthGuard…)
├── Formatters/         # Formato de datos para la UI
├── Layout/             # MainLayout y menú
├── Models/             # Modelos de dominio (ObservationSession, FavoriteLocation, equipo…)
├── Pages/              # Una carpeta por sección (Home, Efemerides, Calculadoras, Planificacion…)
├── Resources/          # Textos .resx (8 idiomas) y catálogos JSON embebidos (DSO y equipo)
├── Services/           # Interfaces de plataforma e implementaciones compartidas, por área
├── State/              # AppState
├── ViewModels/         # ViewModels MVVM
└── wwwroot/            # CSS, JS de interop (mapa, GPS, audio, sql.js), Leaflet y avatares
```

---

## ⚠️ Solución de problemas

- **La web no abre en local:** comprueba que el proyecto de inicio es `ObservApp.Web` con el perfil `https`, o arranca con `.\start-web.ps1`. Guía completa en [Documentacion/Guias/guia-solucion-web-no-abre.md](Documentacion/Guias/guia-solucion-web-no-abre.md).
- **Problemas con el mapa o las ubicaciones:** [Documentacion/Guias/solucion-problemas-ubicaciones.md](Documentacion/Guias/solucion-problemas-ubicaciones.md).
- **`ChangeEventArgs` ambiguo al compilar:** Syncfusion define otro tipo con ese nombre, así que hay que escribir el nombre completo, `Microsoft.AspNetCore.Components.ChangeEventArgs`.
- **Error 42501 al usar una tabla nueva de Supabase:** además de las políticas RLS hace falta un `GRANT` explícito al rol `authenticated`.

---

## 🔗 Documentación

- **[Documentación técnica](Documentacion/Arquitectura/DocumentacionTecnica.md):** arquitectura, modelos, MVVM y servicios de plataforma.
- **[Arquitectura web y depuración](Documentacion/Arquitectura/arquitectura-web-depuracion.md):** cómo ejecutar y depurar la versión web.
- **[Guía rápida de Supabase](Documentacion/Supabase/QUICK_START.md):** backend, autenticación y base de datos.
- **[Catálogo DSO](Documentacion/Catalogos/DSO-Catalog.md):** objetos de cielo profundo y cómo se accede a ellos.
- **[Contexto para asistentes de IA](Documentacion/Claude/CLAUDE_CONTEXT.md):** estado del proyecto, rutas, CI/CD y lecciones aprendidas.

## 📝 Historial de cambios

El historial está en [Documentacion/changelog/](Documentacion/changelog/INDEX.md). Las entradas más recientes:

| Archivo | Contenido |
|---|---|
| [2026_12_planificacion_prevision_astronomica.md](Documentacion/changelog/2026_12_planificacion_prevision_astronomica.md) | Planificador y previsión con Open-Meteo y 7Timer |
| [2026_12_calidad_accesibilidad_refactoring.md](Documentacion/changelog/2026_12_calidad_accesibilidad_refactoring.md) | Tests de arquitectura, accesibilidad por teclado y refactorización |
| [2026_11_perfil_equipo.md](Documentacion/changelog/2026_11_perfil_equipo.md) | Perfil de usuario y equipo |
| [2026_11_sprint_calidad_endurecimiento.md](Documentacion/changelog/2026_11_sprint_calidad_endurecimiento.md) | Seguridad de sesión, CI y cobertura de tests |
| [2026_10-release-1.4.0.md](Documentacion/changelog/2026_10-release-1.4.0.md) | Release 1.4.0 |

---

## 🤝 Contribuciones

Las contribuciones son bienvenidas. Abre un *issue* antes de enviar un *pull request* para comentar el cambio. Al contribuir aceptas que tu aportación se publique con la misma licencia del proyecto.

## 📄 Licencia

ObservApp se distribuye bajo la licencia **[PolyForm Noncommercial 1.0.0](LICENSE.md)**. Puedes usar, estudiar, modificar y compartir el código para cualquier fin **no comercial** (uso personal, aficionados, educación, investigación, organizaciones sin ánimo de lucro), siempre que conserves el aviso de copyright y los términos de la licencia. **No está permitido** ningún uso comercial, incluido publicar la app o una versión derivada de pago, con anuncios o con compras integradas.

Para cualquier uso comercial, abre un [issue en GitHub](https://github.com/ebenito/ObservApp/issues).

El nombre ObservApp y su logo no forman parte de la licencia. Syncfusion es un componente propietario con licencia propia, así que para compilar el proyecto necesitas tu propia clave.
