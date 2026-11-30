namespace ObservApp.Web.Services;

using ObservApp.Shared.Models;
using ObservApp.Shared.Services;

/// <summary>Stub de <see cref="IEquipmentService"/> para el prerender SSR. No accede a Supabase.</summary>
public sealed class SsrEquipmentService : IEquipmentService
{
	public string? LastError => null;

	public event Action? EquipmentChanged
	{
		add { }
		remove { }
	}

	public Task<UserEquipmentSet> GetMyEquipmentAsync(bool forceRefresh = false, CancellationToken cancellationToken = default) =>
		Task.FromResult(UserEquipmentSet.Empty);

	public Task<bool> SaveTelescopeAsync(UserTelescope telescope, CancellationToken cancellationToken = default) => Task.FromResult(false);

	public Task<bool> DeleteTelescopeAsync(Guid telescopeId, CancellationToken cancellationToken = default) => Task.FromResult(false);

	public Task<bool> SetDefaultTelescopeAsync(Guid telescopeId, CancellationToken cancellationToken = default) => Task.FromResult(false);

	public Task<bool> SaveEyepieceAsync(UserEyepiece eyepiece, IReadOnlyCollection<Guid> telescopeIds, CancellationToken cancellationToken = default) => Task.FromResult(false);

	public Task<bool> DeleteEyepieceAsync(Guid eyepieceId, CancellationToken cancellationToken = default) => Task.FromResult(false);

	public Task<bool> SaveCameraAsync(UserCamera camera, CancellationToken cancellationToken = default) => Task.FromResult(false);

	public Task<bool> DeleteCameraAsync(Guid cameraId, CancellationToken cancellationToken = default) => Task.FromResult(false);
}
