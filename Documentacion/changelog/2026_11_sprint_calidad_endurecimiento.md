# 2026-11 — Sprint de calidad y endurecimiento (sesión continua)

## Objetivo
Reducir riesgo operativo y técnico en cuatro ejes:
1. autenticación y seguridad de sesión,
2. robustez de CI/CD,
3. cobertura de pruebas en lógica crítica,
4. observabilidad y manejo de errores localizados.

---

## Cambios realizados

### 1) Seguridad y sesión
- Eliminada persistencia de credenciales (email/contraseña) en app.
- Eliminados:
  - `IAuthCredentialStore`
  - `MauiAuthCredentialStore`
  - `BrowserAuthCredentialStore`
- UI de login simplificada (sin checkbox "Recordarme").
- Se mantiene solo persistencia de `access_token` + `refresh_token`.
- Limpieza de credenciales legacy:
  - MAUI: `auth.supabase.email`, `auth.supabase.password`.
  - Web: `auth.supabase.credentials.enc`, IndexedDB `observapp-auth`.
- Migración Supabase:
  - `SignUp` → `SignUpAsync(SignUpType.Email, ...)`
  - `DefaultSupabaseSessionHandler` → `SessionPersistence.Disabled`
- Persistencia de refresh automático:
  - guardado en `AuthState.TokenRefreshed`
  - limpieza en `AuthState.SignedOut`
- `AuthGuard` refactorizado:
  - nueva pieza testeable `AuthGuardSessionRestorer`
  - logging explícito de fallo en restauración (sin catch silencioso).

### 2) CI/CD y versionado
- `build.yml`:
  - nuevos jobs obligatorios `test-shared` y `test-api`.
  - builds Android/Windows/Web dependen de esos tests.
  - PR en `master` y `develop` ejecuta gates.
  - `build-web` ya no publica en push (se evita duplicidad con workflow SWA).
- Caching en workflows:
  - NuGet cache con `actions/setup-dotnet`.
  - npm cache con `actions/setup-node` para `api/package-lock.json`.
- Normalización GitVersion:
  - `GITVERSION_TOOL_VERSION` por entorno.
  - export homogéneo: `GITVERSION_SEMVER`, `FULLSEMVER`, `INFORMATIONALVERSION`, `MAJOR`, `MINOR`, `MAJORMINORPATCH`.
- Gate selectivo de warnings:
  - `CS0618` como error sobre `ObservApp.Shared` (`net10.0`) en CI.

### 3) Cobertura de tests
- Nuevos tests:
  - `AuthViewModelTests`
  - `HistorialViewModelTests`
  - `HomeViewModelTests`
  - `AuthServiceSessionTests`
  - `SupabaseServiceTests`
  - `AuthGuardSessionRestorerTests`
- Decisión técnica:
  - se evitó añadir bUnit por advisories transitivos en la cadena de test.

### 4) Observabilidad y errores localizados
- `AuthService` ahora registra warning en errores de flujo auth y devuelve mensaje localizado seguro.
- `SupabaseService`:
  - ahora usa `ILogger<SupabaseService>`.
  - en excepciones deja `LastError` localizado (`Obs_Error_Generic`) en vez de texto crudo.
- `HomeViewModel` registra warning si falla la carga de sesiones recientes.
- Nueva clave i18n: `Obs_Error_Generic` en los 8 idiomas.
- Arranque MAUI/WASM/SSR: warning explícito si `SyncfusionLicenseKey` está vacía.

### 5) Higiene de configuración
- Eliminada clave Syncfusion hardcodeada de:
  - `ObservApp/appsettings.Local.json`
  - `ObservApp.Web/appsettings.Local.json`

### 6) Continuación del plan (fase funcional)
- **Exportación ICS** desde Historial:
  - botón de exportación global y por sesión,
  - generación de `.ics` vía `IObservationCalendarExportService`,
  - guardado multiplataforma con `IFileSaveService`.
- **Nuevas calculadoras disponibles**:
  - Resolución (`/calculadoras/resolucion`),
  - Escala de placa (`/calculadoras/escala-placa`),
  - servicios dedicados + tests unitarios.
- **Mejoras de mapa**:
  - nueva capa base nocturna (NASA night lights) en `ObsMap`.
- **Avisos de eclipse (web)**:
  - programación de notificaciones del navegador para contactos futuros,
  - integrado en la calculadora de tiempos de eclipse.
- **Paginación UI**:
  - Historial (10 elementos por página),
  - Gestión de ubicaciones (10 elementos por página).
- **Offline/sync base para observaciones**:
  - `SupabaseService` mantiene caché en memoria y la usa como fallback ante fallo remoto.
- **Migración gradual a DateTimeOffset**:
  - propiedades puente `DateOffset/CreatedAtOffset/UpdatedAtOffset` en `ObservationSession`.
- **Migrations Supabase**:
  - guía de bootstrap desde cero `Documentacion/Supabase/BOOTSTRAP_MIGRATIONS.md`,
  - migración de verificación `20261130100000_bootstrap_schema_verification.sql`.
- **CI quality gate**:
  - ampliado a `CS0618,CS8602` en workflows principales.
- **Test de integración autenticado opcional**:
  - `SupabaseServiceAuthenticatedIntegrationTests` (se activa por variables de entorno).

---

## Validación ejecutada
- `dotnet test --project ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj --configuration Release`
- `dotnet build ObservApp.Shared/ObservApp.Shared.csproj --configuration Release -p:TargetFramework=net10.0 -warnaserror:CS0618`
- `dotnet build ObservApp.Web.Client/ObservApp.Web.Client.csproj --configuration Release --no-restore`
- `dotnet build ObservApp.Web/ObservApp.Web.csproj --configuration Release --no-restore`
- `dotnet build ObservApp/ObservApp.csproj --framework net10.0-windows10.0.26100.0 --configuration Release --no-restore -p:RuntimeIdentifierOverride=win-x64`
- `npm test` en `api/`

Resultado final en sesión:
- .NET tests: **279/279**
- API tests: **6/6**
- Builds Shared/Web.Client/Web/MAUI/Android: **correctos**

---

## Pendientes recomendados (siguiente fase)
1. Tests de integración controlada para `SupabaseService` en escenarios autenticados.
2. Diseño de telemetría/captura de errores multiplataforma (sin exponer secretos).
3. Revisión gradual de warnings de nulabilidad en servicios pendientes.
4. Estrategia de offline/sincronización para observaciones y ubicaciones.
