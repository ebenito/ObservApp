namespace ObservApp.Shared.Services;

using System.Globalization;
using System.Text;
using System.Text.Json;
using ObservApp.Shared.Models;

public sealed class EquipmentCatalogProvider : IEquipmentCatalogProvider
{
	private const string ResourceSuffix = "Resources.equipment-catalog.json";

	private static readonly Lazy<EquipmentCatalog> CatalogItems = new(LoadCatalog, true);

	public EquipmentCatalog Catalog => CatalogItems.Value;

	public IReadOnlyList<TelescopeCatalogEntry> SearchTelescopes(string? query, int max = 20) =>
		Search(Catalog.Telescopes, t => $"{t.Brand} {t.Name} {t.ApertureMm:0} {t.FocalMm:0}", query, max);

	public IReadOnlyList<EyepieceCatalogEntry> SearchEyepieces(string? query, int max = 20) =>
		Search(Catalog.Eyepieces, e => $"{e.Brand} {e.Name}", query, max);

	public IReadOnlyList<CameraCatalogEntry> SearchCameras(string? query, int max = 20) =>
		Search(Catalog.Cameras, c => $"{c.Brand} {c.Name}", query, max);

	/// <summary>
	/// Búsqueda por palabras: cada término debe aparecer en el texto (sin distinguir
	/// mayúsculas ni acentos). Sin consulta devuelve los primeros <paramref name="max"/>.
	/// </summary>
	internal static IReadOnlyList<T> Search<T>(IEnumerable<T> items, Func<T, string> text, string? query, int max)
	{
		var terms = Normalize(query ?? string.Empty)
			.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

		var source = terms.Length == 0
			? items
			: items.Where(item =>
			{
				var haystack = Normalize(text(item));
				return terms.All(term => haystack.Contains(term, StringComparison.Ordinal));
			});

		return source.Take(Math.Max(0, max)).ToList();
	}

	internal static string Normalize(string value)
	{
		var decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
		var builder = new StringBuilder(decomposed.Length);
		foreach (var c in decomposed)
		{
			if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
			{
				continue;
			}

			builder.Append(char.IsLetterOrDigit(c) || c == '.' ? c : ' ');
		}

		return builder.ToString();
	}

	private static EquipmentCatalog LoadCatalog()
	{
		var assembly = typeof(EquipmentCatalogProvider).Assembly;
		var resourceName = assembly
			.GetManifestResourceNames()
			.FirstOrDefault(name => name.EndsWith(ResourceSuffix, StringComparison.OrdinalIgnoreCase));

		if (resourceName is null)
		{
			return new EquipmentCatalog();
		}

		using var stream = assembly.GetManifestResourceStream(resourceName);
		if (stream is null)
		{
			return new EquipmentCatalog();
		}

		try
		{
			var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
			return JsonSerializer.Deserialize<EquipmentCatalog>(stream, options) ?? new EquipmentCatalog();
		}
		catch (JsonException)
		{
			return new EquipmentCatalog();
		}
		catch (IOException)
		{
			return new EquipmentCatalog();
		}
	}
}
