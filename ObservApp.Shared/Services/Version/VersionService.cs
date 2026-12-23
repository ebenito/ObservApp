using System.Reflection;
using System.Text.RegularExpressions;

namespace ObservApp.Shared.Services;

/// <summary>
/// Servicio centralizado para obtener información de versión de la aplicación.
/// Funciona en todas las plataformas: Windows, Android y WebAssembly.
/// </summary>
public interface IVersionService
{
	/// <summary>
	/// Obtiene la versión en formato "mayor.menor.patch" (ej: "1.3.2")
	/// </summary>
	string GetFullVersion();

	/// <summary>
	/// Obtiene la versión formateada para UI (ej: "v1.7.0 · .NET 10")
	/// </summary>
	string GetFormattedVersion();

	/// <summary>
	/// Obtiene solo la versión major.minor (ej: "1.3")
	/// </summary>
	string GetMajorMinorVersion();

	/// <summary>
	/// Obtiene la versión del framework objetivo
	/// </summary>
	string GetTargetFramework();
}

/// <summary>
/// Implementación del servicio de versión.
/// </summary>
public class VersionService : IVersionService
{
	private readonly Version? _assemblyVersion;
	private readonly string? _informationalVersion;
	private const string DefaultVersion = "1.7.0";
	private const string DefaultFramework = ".NET 10";

	public VersionService()
	{
		try
		{
			var assembly = Assembly.GetEntryAssembly()
				?? Assembly.GetExecutingAssembly();
			_assemblyVersion = assembly.GetName().Version;

			var informationalVersion = assembly
				.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
				.InformationalVersion;

			if (!string.IsNullOrWhiteSpace(informationalVersion))
			{
				var match = Regex.Match(informationalVersion, @"(?<!\d)(\d+\.\d+\.\d+)(?!\d)");
				_informationalVersion = match.Success ? match.Groups[1].Value : null;
			}
		}
		catch
		{
			_assemblyVersion = null;
			_informationalVersion = null;
		}
	}

	/// <summary>
	/// Obtiene la versión completa con fallback si no está disponible
	/// </summary>
	public string GetFullVersion()
	{
		if (!string.IsNullOrWhiteSpace(_informationalVersion))
		{
			return _informationalVersion;
		}

		if (_assemblyVersion != null)
		{
			return _assemblyVersion.ToString(3); // major.minor.patch
		}

		return DefaultVersion;
	}

	/// <summary>
	/// Obtiene la versión formateada para mostrar en UI
	/// </summary>
	public string GetFormattedVersion()
	{
		var version = GetFullVersion();
		var framework = GetTargetFramework();
		return $"v{version} · {framework}";
	}

	/// <summary>
	/// Obtiene versión major.minor (sin patch)
	/// </summary>
	public string GetMajorMinorVersion()
	{
		var fullVersion = GetFullVersion();
		var parts = fullVersion.Split('.', 3);
		return parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : fullVersion;
	}

	/// <summary>
	/// Obtiene el nombre del framework objetivo
	/// </summary>
	public string GetTargetFramework()
	{
		return DefaultFramework;
	}
}
