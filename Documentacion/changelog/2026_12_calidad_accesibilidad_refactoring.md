# 2026-12 — Calidad: enforcement de reglas, accesibilidad y refactoring de componentes

**Fecha:** Diciembre 2026
**Commits:** `c66a8c6`, `5c72e99`, `4726cbd`, `d7977fc`, `e2b843d`
**Estado:** ✅ Implementado, build limpio, 338 tests correctos + 1 omitido

---

## Objetivo

Convertir en chequeos automáticos las reglas que solo existían en la documentación,
cerrar las lagunas de accesibilidad por teclado heredadas de la convención
"nunca `<form>`, usar `<div>` + `@onclick`", y reducir los dos componentes más
grandes de la app (Efemerides y CalculadoraTiemposEclipse) extrayendo secciones
a componentes hijos.

---

## Cambios realizados

### 1) Prioridad alta

- Tests unitarios de `RssFeedService` (parseo de noticias RSS, casos límite).
- Aviso en la app cuando las teselas de Google Maps están caídas (`c66a8c6`).
- Actualización de paquetes NuGet a sus últimas versiones (`e1651b1`).

### 2) Prioridad media

#### Enforcement automático de las reglas del proyecto (`5c72e99`)
- Nuevo `ObservApp.Shared.Tests/Architecture/ArchitectureTests.cs` con:
  - **NetArchTest**: `Shared` no debe depender de `Microsoft.Maui` (prefijo,
    cubre `Maui.Essentials`, `Maui.Storage.Preferences`, etc.). Regla documental
    "solo interfaces, nunca APIs nativas" ahora es un test.
  - **Mono.Cecil** (escaneo de IL): fallo si aparece cualquier `new HttpClient(`
    en `ObservApp.Shared` (NetArchTest no inspecciona cuerpos de método).
    Regla "usar IHttpClientFactory" ahora es un test.
- Verificado que ambos detectan violaciones reales mediante sondas contra
  `ObservApp.Web.Client` (que sí tiene `new HttpClient`); sondas eliminadas.
- Convenciones actualizadas en `CLAUDE.md` y `.github/copilot-instructions.md`.

#### Accesibilidad por teclado (`5c72e99`)
- Auditoría de los 25 archivos con `@onclick`: la mayoría ya usaban
  `<button>`/`<a href>` reales; se corrigieron los 10 inaccesibles:
  - Nuevo componente **`ClickableDiv`** (`Components/`): `role="button"`,
    `tabindex`, activación con Enter/Espacio, `aria-label`, `Disabled` y
    splat de atributos. Sin `@onkeydown:preventDefault` (bloquearía Tab).
  - Iconos ℹ️ de `CalculadoraTiemposEclipse` (4 popovers): role/tabindex/teclado
    y `aria-label` localizado.
  - Miniaturas DSO (`DsoSection`, antes inline en `Efemerides`): role/tabindex/teclado.
  - `BackButton`: manejo de Enter/Espacio.
  - Lista del `Mapa` y favoritos/búsqueda de `GestionUbicaciones`: convertidos a `ClickableDiv`.
- Nueva clave localizada `Action_MoreInfo` en los 8 idiomas (`.resx`).

#### Test de integración Supabase en CI (`4726cbd`)
- `SupabaseServiceAuthenticatedIntegrationTests` hacía `return` silencioso sin
  credenciales: en CI aparecía como "passed" sin ejecutarse nada.
- Ahora usa `Assert.Skip` (xUnit v3): se reporta como **omitido** con el motivo
  (`Requiere SUPABASE_URL, SUPABASE_ANON_KEY, OBSAPP_TEST_EMAIL y OBSAPP_TEST_PASSWORD`).
- Suite actual: 338 correctos + 1 omitido (visible, no fingido).

#### Refactoring de componentes enormes (`d7977fc`, `e2b843d`)

**Efemerides.razor: 1171 → 419 líneas** (`d7977fc`)
- `DsoSection.razor`: sección DSO completa (filtros, combos Syncfusion,
  paginación, listado, lightbox), propietaria de su estado de filtros/página.
  El padre solo le pasa los datos calculados; la página se reinicia al llegar
  resultados nuevos (equivalente al comportamiento anterior).
- `DsoVisibilityCard.razor`: tarjeta individual de objeto de cielo profundo.
- Eliminado `DsoList.razor`: componente huérfano (sin usos) que duplicaba el
  markup de tarjeta.
- Los estilos `::deep` del padre siguen aplicando a los hijos (mismo mecanismo
  que `PlanetsSection`/`EclipseBanner`); no hizo falta tocar CSS.

**CalculadoraTiemposEclipse.razor: 1081 → 500 líneas** (`e2b843d`)
- `Formatters/EclipseTimerUiFormatter.cs`: ~430 líneas de lógica de presentación
  pura y estática (SVGs de fase por tipo de evento, timeline SVG, etiquetas
  localizadas, formateo de cuentas atrás, cobertura máxima). Patrón
  `EfemeridesUiFormatter`. Eliminado `BuildPartialSvg` (método muerto).
- `EclipseMetricsPanel.razor` (+`.razor.css`): grid de métricas con popovers;
  el estado del popover es local al panel.
- `EclipseContactsPanel.razor` (+`.razor.css`): timeline de contactos y botones
  de simulación. Los timers/audio/notificaciones siguen en la página; el panel
  solo muestra estado y emite acciones.
- Los estilos de ambos paneles se movieron a sus `.razor.css` propios (el CSS
  scoped del padre, sin `::deep`, no alcanza al markup de los hijos).

### 3) Limpieza (`4726cbd`, `d7977fc`, `e2b843d`)
- Borrado `ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj.Backup.tmp`
  (residuo de Visual Studio) y añadida regla `*.Backup.tmp` a `.gitignore`.
- Eliminado `DsoList.razor` (código muerto, ver arriba).
- Eliminado `BuildPartialSvg` y los `@ref` a `SfComboBox` sin uso.

---

## Archivos

**Nuevos**
- `ObservApp.Shared.Tests/Architecture/ArchitectureTests.cs`
- `ObservApp.Shared/Components/ClickableDiv.razor`
- `ObservApp.Shared/Pages/Efemerides/DsoSection.razor`
- `ObservApp.Shared/Pages/Efemerides/DsoVisibilityCard.razor`
- `ObservApp.Shared/Formatters/EclipseTimerUiFormatter.cs`
- `ObservApp.Shared/Pages/Calculadoras/TiemposEclipse/EclipseMetricsPanel.razor` + `.razor.css`
- `ObservApp.Shared/Pages/Calculadoras/TiemposEclipse/EclipseContactsPanel.razor` + `.razor.css`

**Eliminados**
- `ObservApp.Shared/Pages/Efemerides/DsoList.razor` (huérfano)
- `ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj.Backup.tmp` (residuo)

**Modificados (resumen)**
- `Efemerides.razor` (1171→419), `CalculadoraTiemposEclipse.razor` (1081→500)
  y sus CSS; `BackButton.razor`; `Mapa.razor`; `GestionUbicaciones.razor`;
  los 8 `App.*.resx` (clave `Action_MoreInfo`); `CLAUDE.md`;
  `.github/copilot-instructions.md`; `.gitignore`;
  `ObservApp.Shared.Tests.csproj` (NetArchTest 1.3.2 + Mono.Cecil 0.11.5).

---

## Verificación

- `dotnet build` limpio (proyecto de tests + host web, TFM net10.0).
- Suite completa: **339 tests — 338 correctos, 1 omitido** (integración Supabase).
- Los tests de arquitectura se validaron en negativo (detectan `new HttpClient`
  real y dependencias por prefijo) antes de fiarse de los positivos.
- Pendiente de verificación manual en runtime: `/efemerides` (filtros y popovers
  DSO, lightbox) y `/calculadoras/eclipse-solar` (métricas, contactos, simulación).
