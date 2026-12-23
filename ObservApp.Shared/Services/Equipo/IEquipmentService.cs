namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

/// <summary>
/// Equipo astronómico del usuario autenticado: telescopios, oculares, cámaras y qué
/// oculares usa con cada telescopio.
/// </summary>
public interface IEquipmentService
{
	/// <summary>Mensaje localizado del último error; <c>null</c> si la última operación fue bien.</summary>
	string? LastError { get; }

	/// <summary>Se dispara tras cualquier cambio del equipo.</summary>
	event Action? EquipmentChanged;

	/// <summary>Todo el equipo del usuario (vacío si no hay sesión). Se cachea en memoria.</summary>
	Task<UserEquipmentSet> GetMyEquipmentAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);

	Task<bool> SaveTelescopeAsync(UserTelescope telescope, CancellationToken cancellationToken = default);

	Task<bool> DeleteTelescopeAsync(Guid telescopeId, CancellationToken cancellationToken = default);

	/// <summary>Marca el telescopio como principal y desmarca el resto.</summary>
	Task<bool> SetDefaultTelescopeAsync(Guid telescopeId, CancellationToken cancellationToken = default);

	/// <summary>Guarda el ocular y deja enlazados exactamente los telescopios indicados.</summary>
	Task<bool> SaveEyepieceAsync(UserEyepiece eyepiece, IReadOnlyCollection<Guid> telescopeIds, CancellationToken cancellationToken = default);

	Task<bool> DeleteEyepieceAsync(Guid eyepieceId, CancellationToken cancellationToken = default);

	Task<bool> SaveCameraAsync(UserCamera camera, CancellationToken cancellationToken = default);

	Task<bool> DeleteCameraAsync(Guid cameraId, CancellationToken cancellationToken = default);
}
