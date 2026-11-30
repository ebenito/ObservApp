namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

/// <summary>
/// Todo el equipo del usuario con los enlaces telescopio-ocular. Inmutable: el servicio
/// crea uno nuevo tras cada cambio.
/// </summary>
public sealed class UserEquipmentSet
{
	public static readonly UserEquipmentSet Empty = new([], [], [], []);

	public UserEquipmentSet(
		IReadOnlyList<UserTelescope> telescopes,
		IReadOnlyList<UserEyepiece> eyepieces,
		IReadOnlyList<UserCamera> cameras,
		IReadOnlyList<UserTelescopeEyepiece> links)
	{
		Telescopes = telescopes
			.OrderByDescending(t => t.IsDefault)
			.ThenBy(t => t.CreatedAt)
			.ToList();
		Eyepieces = eyepieces.OrderByDescending(e => e.FocalMm).ToList();
		Cameras = cameras.OrderBy(c => c.CreatedAt).ToList();
		Links = links;
	}

	public IReadOnlyList<UserTelescope> Telescopes { get; }

	/// <summary>Ordenados de mayor a menor focal (de menos a más aumentos).</summary>
	public IReadOnlyList<UserEyepiece> Eyepieces { get; }

	public IReadOnlyList<UserCamera> Cameras { get; }

	public IReadOnlyList<UserTelescopeEyepiece> Links { get; }

	public bool IsEmpty => Telescopes.Count == 0 && Eyepieces.Count == 0 && Cameras.Count == 0;

	/// <summary>Telescopio principal; si ninguno está marcado, el primero.</summary>
	public UserTelescope? DefaultTelescope =>
		Telescopes.FirstOrDefault(t => t.IsDefault) ?? Telescopes.FirstOrDefault();

	public IReadOnlySet<Guid> TelescopeIdsFor(Guid eyepieceId) =>
		Links.Where(l => l.EyepieceId == eyepieceId).Select(l => l.TelescopeId).ToHashSet();

	/// <summary>Oculares que el usuario marcó para usar con ese telescopio.</summary>
	public IReadOnlyList<UserEyepiece> LinkedEyepiecesFor(Guid telescopeId)
	{
		var ids = Links.Where(l => l.TelescopeId == telescopeId).Select(l => l.EyepieceId).ToHashSet();
		return Eyepieces.Where(e => ids.Contains(e.Id)).ToList();
	}

	/// <summary>
	/// Oculares para ofrecer con un telescopio: los enlazados; si no tiene ninguno enlazado,
	/// todos (el usuario aún no ha configurado la relación).
	/// </summary>
	public IReadOnlyList<UserEyepiece> EyepiecesFor(Guid? telescopeId)
	{
		if (telescopeId is null)
		{
			return Eyepieces;
		}

		var linked = LinkedEyepiecesFor(telescopeId.Value);
		return linked.Count > 0 ? linked : Eyepieces;
	}
}
