# 🔭 ObservApp

**Aplicación multiplataforma para astrofotografía y observación astronómica visual**, construida con **.NET 10**, **.NET MAUI** y **Blazor WebAssembly**.

Disponible como app nativa (Android y Windows) y como aplicación web progresiva, compartiendo toda la lógica y componentes UI gracias a una arquitectura de proyecto compartido con abstracción de plataforma mediante inyección de dependencias.

**Estado actual:** Arquitectura compartida MAUI/Web · Geolocalización multiplataforma · Planificador de sesiones · Previsión meteorológica astronómica · Efemérides y calculadoras · Suite de 8 idiomas completa · Autenticación y persistencia con Supabase · Versionado automático con GitVersion.

---

## ✨ Funcionalidades

| Módulo | Descripción | Estado |
|---|---|---|
| 🏠 **Inicio** | Panel de bienvenida y acceso rápido | ✅ Disponible |
| 🗺️ **Mapa** | Gestión de ubicaciones con mapa interactivo (`/mapa`) | ✅ Disponible |
| 📅 **Planificación** | Buscar ubicaciones, preparar objetos visibles y consultar meteo antes de crear/editar una sesión | ✅ Disponible |
| 🌦️ **Previsión astronómica** | Pronóstico horario Open-Meteo + seeing/transparencia 7Timer en `/prevision` | ✅ Disponible |
| 🌌 **Efemérides** | Datos de posición de cuerpos celestes | ✅ Disponible |
| 🧮 **Calculadoras** | Suite de herramientas de cálculo astronómico | ✅ Disponible |
| 📂 **Historial** | Registro y edición directa de sesiones anteriores | ✅ Disponible |
| ⚙️ **Configuración** | Idioma, tema y preferencias | ✅ Disponible |
| 👤 **Autenticación** | Login seguro con Supabase | ✅ Disponible |

### 🧮 Calculadoras incluidas

- ✅ **Sol y Luna** — Tiempos de salida/puesta/tránsito, crepúsculos, fases lunares, eventos anuales
- ✅ **Tiempos de eclipse** — Cálculo de contactos, fases y duración del eclipse solar; incluye avisos sonoros de cada evento del eclipse.
- ✅ **Exposición para eclipses** — Tiempos de exposición por fase usando la fórmula NASA Q
- ✅ **Campo visual (FOV)** — FOV real y aparente para combinaciones telescopio‑ocular
- 🔜 **Aumento y pupila de salida** — Magnificación óptima según equipo *(próximamente)*
- 🔜 **Límite de resolución** — Criterios de Rayleigh y Dawes *(próximamente)*
- 🔜 **Escala de placa** — arcsec/px y campo total del setup de astrofotografía *(próximamente)*

### 🌌 Efemérides

**Catálogo astronómico interactivo** con datos en tiempo real de cuerpos celestes:

- ✅ **Posiciones planetarias** — Altitud, azimut, distancia, brillo e iluminación en cualquier fecha/ubicación
- ✅ **Datos de la Luna** — Fase lunar, iluminación, posición y distancia
- ✅ **Catálogo DSO** — Objetos de cielo profundo (galaxias, nebulosas, cúmulos)
  - 📂 Datos embebidos en: `ObservApp.Shared/Resources/dso-catalog.json`
  - 🔍 Búsqueda por nombre, tipo y magnitud
  - 📊 Información técnica: coordenadas, tamaño, magnitud aparente
- ✅ **Próximos eclipses** — Banner informativo del próximo eclipse visible en tu ubicación
- ✅ **Bandera de eclipse** — Indicador visual cuando hay un eclipse próximo

**Datos astronómicos precisos:** Usa CosineKitty.AstronomyEngine para cálculos sin conexión a internet.

### 🗺️ Gestión de Ubicaciones

- ✅ **Ubicaciones favoritas** — Guarda ubicaciones con mapa interactivo Leaflet
- ✅ **Búsqueda de lugares** — Integración con Nominatim (OpenStreetMap)
- ✅ **Consulta automática de altitud** — API Open-Meteo Elevation
- ✅ **Geolocalización** — GPS/navegador para ubicación actual
- ✅ **Reutilización en Planificación** — Búsqueda por nombre, mapa y autocompletado de latitud, longitud y altitud

### 📅 Planificación y sesiones

- ✅ **Ubicación completa** — Selector de favoritas/ubicaciones guardadas, búsqueda por nombre, mapa y GPS
- ✅ **Objetos observados o planificados** — Título y acción adaptados a una fecha pasada, presente o futura
- ✅ **Sugerencias de objetos visibles** — Recomendaciones para la fecha, hora, ubicación y ventana de observación, seleccionables con checks
- ✅ **Alta manual de objetos** — Conserva la edición detallada de nombre, tipo, constelación, ocular, aumentos, valoración y notas
- ✅ **Previsión integrada** — Ventana meteorológica de la sesión con nubes, precipitación, viento, rocío y calidad óptica
- ✅ **Seeing y transparencia** — Autocompletado desde los datos disponibles sin sobrescribir valores editados manualmente
- ✅ **Historial** — Las sesiones de portada e historial abren directamente su planificación para edición completa

### 🌦️ Previsión astronómica

La página `/prevision` combina dos fuentes con responsabilidades diferenciadas:

- **Open-Meteo Forecast (resolución horaria):** nubosidad total y por capas (bajas, medias y altas), temperatura, humedad, punto de rocío, precipitación, viento en superficie, rachas y jet stream.
- **7Timer! ASTRO (bloques de 3 h):** seeing, transparencia y `lifted_index` para calidad óptica. Los bloques se alinean con las horas de Open-Meteo en UTC.
- **Fallback óptico:** si 7Timer no aporta seeing o transparencia para una hora, se muestra una estimación de Open-Meteo cuando hay datos suficientes. Los valores estimados se distinguen únicamente por color de texto y una leyenda bajo la tabla.
- **Lectura observacional:** seeing expresado como rango de segundos de arco, transparencia como magnitudes perdidas por masa de aire e indicadores de aptitud para planetaria/estrellas dobles y cielo profundo.
- **Caché:** 60 minutos por coordenadas redondeadas para evitar solicitudes redundantes.
- **Accesibilidad:** tooltips disponibles con hover, foco de teclado, `title` y ARIA en Seeing y Transparencia.

---

## 🏗️ Arquitectura

```
ObservApp/
├── ObservApp/              # .NET MAUI — Android & Windows (nativa)
├── ObservApp.Web/          # Blazor Server — host SSR + API
├── ObservApp.Web.Client/   # Blazor WebAssembly — cliente interactivo
└── ObservApp.Shared/       # Lógica compartida: páginas, componentes, servicios, i18n, ViewModels, state
```

### Principios de diseño

- **Código compartido al máximo**: todas las páginas y componentes Razor viven en `ObservApp.Shared` (Razor Class Library) y son consumidos por MAUI y Web sin duplicación.
- **Abstracción de plataforma**: interfaces (`ISettingsService`, `ILocalizationService`, `IGeolocationService`) con implementaciones específicas por plataforma:
  - **MAUI:** `MauiSettingsService` (Preferences nativo), `LocalizationService` (cambio dinámico de idioma), `MauiGeolocationService` (IGeolocation)
  - **Web:** `WebSettingsService` (localStorage vía JSInterop), `WebLocalizationService` (CultureInfo en cliente), `WebGeolocationService` (Geolocation API del navegador)
  - **SSR:** `SsrGeolocationService` (stub — sin acceso GPS en servidor)
- **Estado centralizado**: `AppState` como servicio singleton con notificación reactiva de cambios (`OnStateChanged`).
- **Patrón MVVM con CommunityToolkit.Mvvm:** ViewModels reutilizables (`BaseViewModel`, `HistorialViewModel`, `ConfiguracionViewModel`) con source generators para propiedades observables.
- **Router multi-ensamblado:** Soporte para páginas `@page` tanto en `ObservApp.Shared` como en proyectos hosts.

---

## 🌍 Idiomas soportados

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

El idioma se persiste automáticamente: en web mediante `localStorage`, en MAUI mediante las preferencias nativas del dispositivo.

---

## 🛠️ Stack tecnológico

| Tecnología | Versión | Uso |
|---|---|---|
| **.NET** | 10 | Framework base |
| **.NET MAUI** | 10 | App nativa Android / Windows |
| **Blazor WebAssembly** | .NET 10 | App web interactiva (cliente) |
| **Blazor SSR** | .NET 10 | Host web con renderizado en servidor |
| **CommunityToolkit.Mvvm** | 8.4.0 | ViewModels con source generators |
| **Syncfusion Blazor** | Última | Componentes UI avanzados |
| **Leaflet.js** | Última | Mapas interactivos para ubicaciones |
| **CosineKitty.AstronomyEngine** | Última | Cálculos astronómicos offline precisos |
| **Open-Meteo Forecast/Elevation** | API pública | Meteorología horaria, elevación y fallback óptico |
| **7Timer! ASTRO** | API pública | Seeing, transparencia y estabilidad atmosférica en bloques de 3 h |
| **JSInterop** | .NET 10 | Acceso a APIs del navegador desde .NET |
| **Supabase** | 1.6.0 | Backend serverless: autenticación y BD PostgreSQL |
| **GitVersion** | 6.0.0 | Versionado automático basado en tags Git |

---

## 🔐 Autenticación y Base de Datos

### Supabase (Backend Serverless)

ObservApp utiliza **Supabase** para gestión de usuarios y persistencia de datos:

#### Funcionalidades implementadas:

- ✅ **Autenticación segura** — Login/Signup con Supabase Auth (soporta proveedores OAuth)
- ✅ **Base de datos PostgreSQL** — Tablas para sesiones de observación, favoritos y preferencias
- ✅ **Realtime** — Sincronización en tiempo real de cambios
- ✅ **Session management** — Persistencia de tokens y gestión de sesiones
- ✅ **Sesiones de observación** — Crear, editar y recuperar historiales de observación

#### Tablas principales:

```sql
-- Usuarios (gestionados automáticamente por Supabase Auth)
-- users (id, email, created_at, ...)

-- Sesiones de observación
observation_sessions (
  id UUID PRIMARY KEY,
  user_id UUID REFERENCES auth.users,
  date TIMESTAMPTZ NOT NULL,
  title TEXT NOT NULL,
  notes TEXT,
  latitude DOUBLE PRECISION,
  longitude DOUBLE PRECISION,
  altitude_m DOUBLE PRECISION,
  location_name TEXT,
  seeing INTEGER CHECK (seeing >= 1 AND seeing <= 5),
  transparency INTEGER CHECK (transparency >= 1 AND transparency <= 5),
  targets JSONB DEFAULT '[]'::jsonb,
  created_at TIMESTAMPTZ DEFAULT now(),
  updated_at TIMESTAMPTZ DEFAULT now()
)

-- Ubicaciones favoritas
favorite_locations (
  id UUID PRIMARY KEY,
  user_id UUID REFERENCES auth.users,
  name TEXT NOT NULL,
  latitude DOUBLE PRECISION NOT NULL,
  longitude DOUBLE PRECISION NOT NULL,
  altitude_m DOUBLE PRECISION NOT NULL DEFAULT 0,
  is_favorite BOOLEAN NOT NULL DEFAULT true,
  created_at TIMESTAMPTZ DEFAULT now()
)
```

#### Acceso desde código:

```csharp
// inyectado en componentes o ViewModels
@inject IObservationService ObservationService
@inject IFavoriteLocationsService FavoriteLocationsService

// Crear o actualizar sesión de observación
var saved = await ObservationService.SaveAsync(new ObservationSession { ... });

// Recuperar sesiones del usuario autenticado
var sessions = await ObservationService.GetAllAsync();

// Guardar ubicación favorita (Supabase con fallback local)
await FavoriteLocationsService.SaveFavoriteLocationAsync(new FavoriteLocation { ... });
```

---

## 📦 Versionado con GitVersion

La **única fuente de verdad** del número de versión son los **tags Git** `vX.Y.Z` (y las releases de GitHub asociadas a ellos). Nadie escribe la versión a mano: la calcula GitVersion a partir del último tag alcanzable desde la rama.

### Cómo funciona

| Dónde | Quién calcula | Resultado |
|---|---|---|
| Visual Studio / `dotnet build` local | `GitVersion.MsBuild` (referenciado desde `Directory.Build.props`) | Misma versión que CI, en cada compilación |
| GitHub Actions | `dotnet-gitversion` en el workflow, exportado como variables `GITVERSION_*` | Se inyecta en APK, MSIX y Web |
| Sin repo git (zip del código) | Valor de reserva en `Directory.Build.props` | Mantenerlo alineado con el último tag |

Reglas de `gitversion.yml`:

- `master`: la versión es exactamente el último tag; commits posteriores incrementan **patch**.
- `develop`: a partir del último tag incrementa **minor** (`v1.3.5` → `1.4.0`), sin sufijo de prerelease.
- Solo cuentan tags con el formato **`v` + tres números** (`v1.4.0`). Tags como `v.1.3.4` o `v1.3.3.1` se ignoran.

La versión visible en Android (`versionName`) y en el MSIX de Windows sale de `ApplicationDisplayVersion`, que toma `MajorMinorPatch` de GitVersion. El manifiesto `Package.appxmanifest` lleva `Version="0.0.0.0"` a propósito: MAUI lo rellena.

### Publicar una release

```powershell
# 1. Fusionar develop en master (PR) y situarse en el commit de merge
git checkout master && git pull

# 2. Crear el tag y la release en GitHub (el tag define la versión)
git tag v1.4.0
git push origin v1.4.0
gh release create v1.4.0 --generate-notes

# 3. Llevar el tag de vuelta a develop para que la siguiente versión parta de él
git checkout develop && git merge master && git push
```

### Ver la versión actual

```powershell
.\Get-Version.ps1          # requiere GitVersion.Tool: dotnet tool install -g GitVersion.Tool
```

---

## 🚀 Ejecución rápida

### ⚠️ Importante: ¿Qué proyecto ejecutar?

**ObservApp** tiene dos proyectos web:
- **`ObservApp.Web`** ← **Este es el que debes ejecutar** (servidor + host)
- **`ObservApp.Web.Client`** ← Cliente WASM (se carga automáticamente en el navegador)

**Siempre ejecuta `ObservApp.Web` como proyecto de inicio.** El cliente se descarga automáticamente cuando abres el navegador.

---

### Opción 1: Scripts automatizados (Recomendado)

**Versión Web:**
```powershell
# PowerShell
.\start-web.ps1

# O con CMD
start-web.bat
```

El navegador se abrirá automáticamente en `https://localhost:7294`

**Versión MAUI:**
```powershell
# Desde Visual Studio: establecer ObservApp como proyecto de inicio y presionar F5
```

### Opción 2: Línea de comandos manual

**Versión Web:**
```powershell
cd ObservApp.Web
dotnet watch run --launch-profile https
```

**Versión MAUI (Android):**
```powershell
dotnet build ObservApp -f net10.0-android
# Luego desplegar desde Visual Studio al emulador o dispositivo
```

### Opción 3: Visual Studio 2026

1. **Abrir** `ObservApp.slnx` en Visual Studio 2026
2. **Establecer proyecto de inicio:**
   - Para Web: Clic derecho en `ObservApp.Web` → "Establecer como proyecto de inicio"
   - Para MAUI: Clic derecho en `ObservApp` → "Establecer como proyecto de inicio"
3. **Seleccionar perfil de depuración:**
   - Web: Seleccionar `https` en el desplegable superior
   - MAUI: Seleccionar `Windows Machine` o dispositivo Android
4. **Presionar F5** para ejecutar

**Tip:** Puedes configurar proyectos de inicio múltiples para ejecutar Web y MAUI simultáneamente:
- Clic derecho en la solución → Propiedades → Proyectos de inicio → Proyectos de inicio múltiples

---

## 🚀 Requisitos y compilación

### Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Visual Studio 2026](https://visualstudio.microsoft.com/) con las cargas de trabajo:
  - **.NET MAUI** (para la app nativa)
  - **ASP.NET y desarrollo web** (para la app web)
- Android SDK (API 24+) para el target Android

### Clonar y compilar

```powershell
git clone https://github.com/ebenito/ObservApp.git
cd ObservApp
dotnet restore
dotnet build
```

### Configuración requerida

#### Credenciales (Supabase y Syncfusion)

Antes de ejecutar, debes crear archivos `appsettings.Local.json` en:
- `ObservApp/appsettings.Local.json` (para MAUI; se embebe en la app)
- `ObservApp.Web/appsettings.Local.json` (para la web en desarrollo; el host la sirve al cliente WASM vía `/api/client-config`)

En CI estos ficheros se generan desde los secretos `SUPABASE_URL`, `SUPABASE_ANON_KEY` y `SYNCFUSION_LICENSE_KEY` del repositorio.

**Plantilla:**

```json
{
  "SupabaseUrl": "https://tu-proyecto.supabase.co",
  "SupabaseAnonKey": "tu-clave-anonima",
  "SyncfusionLicenseKey": "tu-clave-syncfusion"
}
```

#### Obtener credenciales:

1. **Supabase** — Crea proyecto en [supabase.com](https://supabase.com)
   - Ve a: Configuración → API → URL y Anon Key
   - Copia ambas en `appsettings.Local.json`

2. **Syncfusion** — Obtén licencia (community/comercial)
   - Acceso a: [syncfusion.com/products/licenses](https://www.syncfusion.com/products/licenses)
   - Copia clave en `appsettings.Local.json`

> ℹ️ **Nota:** Los archivos `appsettings.Local.json` están en `.gitignore` para proteger las credenciales.

---

## 🔗 Documentación adicional

- **[Guía rápida de Supabase](Documentacion/Supabase/QUICK_START.md)** — Configurar backend, autenticación y BD
- **[Catálogo DSO](Documentacion/Catalogos/DSO-Catalog.md)** — Objetos de cielo profundo y API de acceso
- **[Arquitectura en detalle](Documentacion/Arquitectura/DocumentacionTecnica.md)** — Diagramas y patrones de diseño
- **[Contexto para asistentes de IA](Documentacion/Claude/CLAUDE_CONTEXT.md)** — Estado real del proyecto, rutas, CI/CD y lecciones aprendidas
- **[Arquitectura web y depuración](Documentacion/Arquitectura/arquitectura-web-depuracion.md)** — Cómo ejecutar y depurar la versión web

---

## ⚠️ Solución de problemas

### La versión web no abre el navegador

Consulta la guía detallada: [Documentacion/Guias/guia-solucion-web-no-abre.md](Documentacion/Guias/guia-solucion-web-no-abre.md)

**Solución rápida:**
1. Verificar que `ObservApp.Web` es el proyecto de inicio en Visual Studio
2. Verificar que el perfil `https` está seleccionado
3. O ejecutar desde terminal: `.\start-web.ps1`

### El mapa no se muestra después de búsqueda

Consulta: [Documentacion/Guias/solucion-problemas-ubicaciones.md](Documentacion/Guias/solucion-problemas-ubicaciones.md)

**Solución:** Ya está corregido en la última versión. El mapa se inicializa automáticamente si no existe.

### Errores de compilación con Syncfusion

Asegúrate de calificar completamente `ChangeEventArgs` cuando Syncfusion esté presente:
```csharp
private void OnChanged(Microsoft.AspNetCore.Components.ChangeEventArgs e)
```

---

## 📱 Plataformas soportadas

| Plataforma | Versión mínima |
|---|---|
| Android | 7.0 (API 24) |
| Windows | Windows 10 1803 (build 17763) |
| Web | Cualquier navegador moderno con soporte WebAssembly |

---

## 📁 Estructura del proyecto compartido

```
ObservApp.Shared/
├── Layout/               # MainLayout, NavMenu
├── Pages/                # Páginas Razor (Home, CalculadoraSolLuna, Configuracion…)
├── Components/           # Componentes reutilizables
├── Models/               # ObservationSession, ObservationTarget, enumeraciones
├── Resources/Strings/    # Archivos .resx de localización (es, en, fr, de, it, pt, ru, ar)
├── Services/             # Interfaces: ISettingsService, ILocalizationService, IGeolocationService
├── State/                # AppState — estado global reactivo
├── ViewModels/           # BaseViewModel, HistorialViewModel, ConfiguracionViewModel
└── wwwroot/
    ├── app.css
    └── geolocation.js    # JSInterop wrapper para Geolocation API
```

---

## 📚 Documentación técnica completa

Para entender la arquitectura, refactorizaciones, modelos de dominio, patrones MVVM, servicios de plataforma y TODOs pendientes, consulta la documentación técnica:

**→ [Documentacion/Arquitectura/DocumentacionTecnica.md](Documentacion/Arquitectura/DocumentacionTecnica.md)**

---

## 📝 Historial de cambios

El historial de cambios y releases se mantiene en la carpeta `Documentacion/changelog/`:

| Archivo | Descripción |
|---------|-------------|
| [2026_12_planificacion_prevision_astronomica.md](Documentacion/changelog/2026_12_planificacion_prevision_astronomica.md) | Planificador, previsión Open-Meteo/7Timer, migraciones, navegación y localización |
| [2026_09_25_MejorasCopilot.md](Documentacion/changelog/2026_09_25_MejorasCopilot.md) | Mejoras técnicas: DI, eliminación de `eval`, catálogo RSS centralizado |
| [2026_08-Efemerides.md](Documentacion/changelog/2026_08-Efemerides.md) | Feature: página de Efemérides con catálogo DSO embebido y filtros |
| [2025_01-autenticacion-supabase.md](Documentacion/changelog/2025_01-autenticacion-supabase.md) | Feature: autenticación Supabase y persistencia de sesiones de observación |
| [2026_07-calculadora-tiempos-eclipse.md](Documentacion/changelog/2026_07-calculadora-tiempos-eclipse.md) | Feature: Calculadora de tiempos de eclipse solar con avisos sonoros y simulación en tiempo real |
| [2026_06-refactoring-arquitectura-completa.md](Documentacion/changelog/2026_06-refactoring-arquitectura-completa.md) | Refactoring: arquitectura con abstracción de servicios, MVVM, geolocalización multiplataforma |
| [2026_05-fix-cambio-idioma-sidebar.md](Documentacion/changelog/2026_05-fix-cambio-idioma-sidebar.md) | Fix: cambio de idioma y menú hamburguesa inoperativos en Blazor WASM |
| [2026_04-arquitectura-base.md](Documentacion/changelog/2026_04-arquitectura-base.md) | Arquitectura base inicial |

---

## 🤝 Contribuciones

Las contribuciones son bienvenidas. Por favor, abre un *issue* antes de enviar un *pull request* para discutir los cambios propuestos.

---

## 📄 Licencia

Este proyecto está bajo la licencia **MIT**.
