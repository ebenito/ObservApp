# Vibe coding — Guía de sesión ObservApp

> Guía práctica para trabajar con GitHub Copilot o Claude Code en este proyecto.
> Antes de cada sesión: este fichero + `CLAUDE.md` + `Documentacion/Claude/CLAUDE_CONTEXT.md`.

---

## Arranque rápido de sesión

```
1. Abrir Visual Studio 2026 con ObservApp.slnx
2. Rama de trabajo: develop o una rama feature/ creada desde develop
3. Decirle al agente: "Lee CLAUDE.md antes de empezar"
4. Describir la tarea en español
5. Revisar el plan antes de confirmar la implementación
```

---

## Cómo pedir cambios al agente

### ✅ Fórmulas que funcionan bien

```
"Añade una nueva calculadora de [X]. Sigue las convenciones de CalculadoraFOV.razor."
"Implementa [funcionalidad] en ObservApp.Shared. Recuerda: solo interfaces inyectadas."
"Añade la clave de localización '[Clave]' a App.es.resx y sus 7 traducciones."
"Crea el servicio I[X]Service en Shared y sus implementaciones Maui, Web y Ssr."
"Añade tests unitarios en ObservApp.Shared.Tests para [clase]."
```

### ❌ Fórmulas que generan problemas

```
"Añade [X] al menú lateral"           → El menú no se toca para nuevas calculadoras
"Usa Preferences directamente en..."   → Solo en MauiSettingsService (lo comprueban los tests de arquitectura)
"Hardcodea el texto en español"        → Siempre a través de IStringLocalizer
"Instancia un HttpClient nuevo"        → Usar IHttpClientFactory (lo comprueban los tests de arquitectura)
"Haz push" sin revisar                 → Cada push lanza la CI completa: agrupar commits y confirmar antes
```

---

## Checklist antes de aceptar código generado

- [ ] ¿El componente solo inyecta interfaces?
- [ ] ¿Todos los textos visibles usan `@L["Clave"]`?
- [ ] ¿La clave existe en `App.es.resx` y en los otros 7 `.resx`?
- [ ] ¿El cálculo astronómico está en un servicio con tests, no en el componente?
- [ ] ¿La altitud del `Observer` va en **metros**?
- [ ] ¿No hay `<form>` en el Razor y los elementos interactivos funcionan con teclado (`<ClickableDiv>`)?
- [ ] ¿Las páginas privadas tienen `<AuthGuard>`?
- [ ] ¿Las tablas nuevas de Supabase tienen RLS y `GRANT` a `authenticated`?
- [ ] ¿Compila sin avisos nuevos y pasan los tests?

---

## Patrones de código frecuentes

### Nuevo componente Razor en Shared

```razor
@page "/mi-ruta"
@inject IStringLocalizer<App> L
@inject ISettingsService SettingsService

<div class="mi-componente">
	<h1>@L["MiTitulo"]</h1>
</div>

@code {
	// Estado local del componente
	private bool _showDetail;
}
```

### Nuevo servicio multiplataforma

```
1. ObservApp.Shared/Services/MiDominio/IMiService.cs        → interfaz
2. ObservApp.Shared/Services/MiDominio/MiService.cs         → implementación compartida (si se puede)
3. ObservApp/Services/MiDominio/MauiMiService.cs            → implementación MAUI (AddSingleton)
4. ObservApp.Web.Client/Services/MiDominio/WebMiService.cs  → implementación WASM (AddScoped)
5. ObservApp.Web/Services/MiDominio/SsrMiService.cs         → stub SSR (AddScoped)
```

### Añadir una clave de localización

```
1. App.es.resx  → clave + valor en español
2. App.en.resx  → traducción al inglés
3. App.fr.resx, App.de.resx, App.it.resx, App.pt.resx, App.ru.resx, App.ar.resx → resto
```

### Activar una calculadora

En `ObservApp.Shared/Pages/Calculadoras/Calculadoras.razor`, cambiar la tarjeta de `calchub-card--soon` a `calchub-card--available` y darle `href`:

```razor
<a class="calchub-card calchub-card--available" href="/calculadoras/mi-ruta">
```

---

## Comandos útiles

```powershell
# Build completo
dotnet build ObservApp.slnx

# Tests
dotnet test --project ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj
cd api; npm test

# Web en local
.\start-web.ps1

# Versión calculada por GitVersion
.\Get-Version.ps1
dotnet-gitversion --output json --no-fetch --show-variable SemVer
```

---

## Archivos de referencia por tarea

| Tarea | Archivos a leer primero |
|---|---|
| Nueva calculadora | `CalculadoraFOV.razor`, `Calculadoras.razor`, `Services/Calculadoras/FOV/` |
| Página con mapa | `ObsMap.razor`, `Mapa.razor`, `GestionUbicaciones.razor`, `leaflet-map.js` |
| Autenticación | `AuthService.cs`, `AuthViewModel.cs`, `Login.razor`, `MainLayout.razor` |
| Efemérides | `EfemeridesAstronomyService.cs`, `EfemeridesUiFormatter.cs`, `EfemeridesViewModel.cs` |
| Previsión meteorológica | `AstronomyWeatherService.cs`, `PrevisionViewModel.cs`, `PrevisionAstronomica.razor` |
| Noticias / RSS | `RssFeedService.cs`, `ArticleService.cs`, `Senales.razor`, `api/` |
| Sesiones de observación | `SupabaseService.cs`, `HistorialViewModel.cs`, `Planificacion.razor`, `LocationEntrySync.cs` |
| Perfil y equipo | `Perfil.razor`, `Services/Equipo/`, `MyEquipmentPicker.razor`, `equipment-catalog.json` |
| Catálogo DSO | `DsoCatalogProvider.cs`, `dso-catalog.json`, `DsoSection.razor`, `DsoFilterItem.razor` |
