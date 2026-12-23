namespace ObservApp.Shared.Models;

/// <summary>
/// Galería de avatares predefinidos. El <see cref="AvatarDefinition.Id"/> es lo que se guarda
/// en <c>profiles.avatar_id</c>; no cambiarlo nunca una vez publicado (se puede cambiar la
/// imagen, no el identificador). Las imágenes están en <c>wwwroot/avatars/</c>.
/// </summary>
public static class AvatarCatalog
{
	public const string DefaultId = "saturn";

	private const string BasePath = "_content/ObservApp.Shared/avatars/";

	public static readonly IReadOnlyList<AvatarDefinition> All =
	[
		new("saturn", "Avatar_Saturn", "saturn.svg"),
		new("moon", "Avatar_Moon", "moon.svg"),
		new("sun", "Avatar_Sun", "sun.svg"),
		new("earth", "Avatar_Earth", "earth.svg"),
		new("mars", "Avatar_Mars", "mars.svg"),
		new("jupiter", "Avatar_Jupiter", "jupiter.svg"),
		new("galaxy", "Avatar_Galaxy", "galaxy.svg"),
		new("nebula", "Avatar_Nebula", "nebula.svg"),
		new("comet", "Avatar_Comet", "comet.svg"),
		new("telescope", "Avatar_Telescope", "telescope.svg"),
		new("constellation", "Avatar_Constellation", "constellation.svg"),
		new("eclipse", "Avatar_Eclipse", "eclipse.svg"),
	];

	/// <summary>Devuelve el avatar con ese id o el predeterminado si no existe.</summary>
	public static AvatarDefinition Get(string? id) =>
		All.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase))
		?? All.First(a => a.Id == DefaultId);

	public static bool Exists(string? id) =>
		All.Any(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));

	/// <summary>Ruta relativa de la imagen, válida en MAUI y en Web.</summary>
	public static string GetImagePath(string? id) => BasePath + Get(id).FileName;
}

/// <param name="Id">Identificador persistido en Supabase.</param>
/// <param name="NameKey">Clave de recurso con el nombre traducido.</param>
/// <param name="FileName">Fichero en <c>wwwroot/avatars/</c>.</param>
public sealed record AvatarDefinition(string Id, string NameKey, string FileName);
