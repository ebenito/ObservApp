# Guía: actualizar GitVersion de 6.x a 7.x

Probado en local el 24-12-2026 con GitVersion 7.0.2 (`GitVersion.MsBuild` y `GitVersion.Tool`).

**Estado:** aplicada en la rama `feature/net11` (24-12-2026).

## Por qué falla al actualizar el NuGet

GitVersion 7 ya no lee `gitversion.yml` en formato v6 y la compilación se para con:

```
The configuration file uses the legacy v6 configuration structure, but GITVERSION_CONFIGURATION_VERSION=v7 is selected.
```

Además, la CI instala `GitVersion.Tool 6.3.0` y lee el mismo `gitversion.yml`. Por eso hay que actualizar a la vez el paquete, la herramienta de la CI y el fichero de configuración. Si solo se toca uno, algo se rompe.

## Comprobación previa (ya hecha)

Con la configuración migrada, v7 calcula **exactamente las mismas versiones** que v6:

| Rama | FullSemVer v6 | FullSemVer v7 | AssemblySemVer v6 / v7 |
|---|---|---|---|
| `develop` | 1.7.0 | 1.7.0 | 1.7.0.0 / 1.7.0.0 |
| `master` | 1.4.0 | 1.4.0 | 1.4.0.0 / 1.4.0.0 |
| `feature/net11` | 1.7.1-net11.1+2 | 1.7.1-net11.1+2 | 1.7.1.1 / 1.7.1.1 |

## Pasos

### 1. Rama de trabajo

```powershell
git checkout develop; git checkout -b chore/gitversion-7
```

### 2. Desactivar la telemetría

GitVersion 7 envía por defecto estadísticas de uso a PostHog. Para desactivarlo, define la variable de usuario y reinicia Visual Studio:

```powershell
[Environment]::SetEnvironmentVariable('DO_NOT_TRACK', '1', 'User')
```

### 3. Migrar `gitversion.yml`

```powershell
dotnet tool update -g GitVersion.Tool --version 7.0.2
dotnet-gitversion config migrate --in-place --telemetry-opt-out
```

Revisa el diff. Las mismas claves deben quedar agrupadas bajo `calculation:` (modo, ramas, `tag-prefix`, `ignore`) y `output:` (los dos `*-versioning-scheme`). Los valores no deben cambiar.

### 4. Paquete NuGet (una sola versión)

- `Directory.Build.props`: `GitVersion.MsBuild` de `6.3.0` a `7.0.2`.
- **Borra** las líneas `<PackageReference Update="GitVersion.MsBuild" Version="..." />` de los 5 `.csproj` (`ObservApp`, `ObservApp.Shared`, `ObservApp.Shared.Tests`, `ObservApp.Web`, `ObservApp.Web.Client`). Las añade el gestor NuGet de VS y son las que desincronizan la versión. Con dejarla solo en `Directory.Build.props` es suficiente.

### 5. CI: herramienta y sintaxis nueva

GitVersion 7 ya **no acepta la sintaxis con barra** (`/output json` da `Could not parse command line parameter 'json'`).

En `.github/workflows/build.yml` y en `azure-static-web-apps-delightful-wave-0727d6003.yml`:

```yaml
env:
  GITVERSION_TOOL_VERSION: '7.0.2'
  DO_NOT_TRACK: '1'          # telemetría desactivada
```

| Antes (v6) | Después (v7) |
|---|---|
| `dotnet-gitversion /output json /nofetch` | `dotnet-gitversion --output json --no-fetch` |
| `... /diag gitversion.log` (workflow de Azure) | `... --diagnose --log-file gitversion.log` |

`DO_NOT_TRACK` es **obligatorio** en el workflow de Azure. Allí la salida se redirige con `2>&1` al JSON, y el aviso de telemetría que se escribe en stderr lo corrompería.

### 6. Scripts y documentación

- `Get-Version.ps1` línea 25: `dotnet-gitversion --output json --no-fetch`.
- v7 renombra `CommitsSinceVersionSource` a `CommitCountSourceDistance` (`Get-Version.ps1` línea 33). Los workflows solo usan `SemVer`, `FullSemVer`, `InformationalVersion`, `Major`, `Minor` y `MajorMinorPatch`, que no cambian.
- `Get-Version.ps1` necesita BOM UTF-8: sin él, Windows PowerShell 5.1 lee mal los emojis y el script no funciona.
- `config migrate` borra los comentarios de `gitversion.yml`; hay que volver a ponerlos a mano.
- `CLAUDE.md` (sección CI/CD): "GitVersion 6.3" pasa a "GitVersion 7".

### 7. Verificar en local

```powershell
dotnet-gitversion --output json --no-fetch --show-variable FullSemVer   # misma versión que antes
dotnet build ObservApp.slnx
dotnet test --project ObservApp.Shared.Tests/ObservApp.Shared.Tests.csproj
```

### 8. Verificar en la CI

Abre un PR hacia `develop`. En el log del paso *Calculate version with GitVersion* comprueba que:

- `build.yml` muestra la versión esperada (si falla, el job se para).
- En el workflow de Azure **no** aparece `using fallback version`. Ese workflow no falla si GitVersion da error: publica con una versión de reserva, así que hay que mirarlo a mano.

## Marcha atrás

Basta con revertir el commit: paquete, herramienta y configuración vuelven juntos a v6.
