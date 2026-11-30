namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

/// <summary>Perfil del usuario autenticado (tabla <c>profiles</c>).</summary>
public interface IProfileService
{
	/// <summary>Mensaje localizado del último error; <c>null</c> si la última operación fue bien.</summary>
	string? LastError { get; }

	/// <summary>Se dispara cuando cambia el perfil guardado (nick o avatar).</summary>
	event Action? ProfileChanged;

	/// <summary>Perfil del usuario actual; <c>null</c> si no hay sesión o aún no lo ha creado.</summary>
	Task<UserProfile?> GetMyProfileAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);

	/// <summary>True si el nick está libre (o ya es del propio usuario).</summary>
	Task<bool?> IsNickAvailableAsync(string nick, CancellationToken cancellationToken = default);

	/// <summary>
	/// Crea o actualiza el perfil y sincroniza el nick con <c>user_metadata.display_name</c>.
	/// </summary>
	Task<UserProfile?> SaveMyProfileAsync(string nick, string avatarId, CancellationToken cancellationToken = default);
}
