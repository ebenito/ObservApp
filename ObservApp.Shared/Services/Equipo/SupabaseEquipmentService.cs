namespace ObservApp.Shared.Services;

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ObservApp.Shared.Models;
using AppStrings = ObservApp.Resources.Strings.App;
using SupabaseClient = Supabase.Client;

/// <summary>
/// Implementación de <see cref="IEquipmentService"/> sobre las tablas <c>user_telescopes</c>,
/// <c>user_eyepieces</c>, <c>user_cameras</c> y <c>user_telescope_eyepieces</c>. Común a MAUI y Web.
/// </summary>
public sealed class SupabaseEquipmentService : IEquipmentService
{
	private readonly SupabaseClient _supabase;
	private readonly IStringLocalizer<AppStrings> _l;
	private readonly ILogger<SupabaseEquipmentService> _logger;
	private readonly SemaphoreSlim _initializeLock = new(1, 1);
	private readonly SemaphoreSlim _loadLock = new(1, 1);
	private bool _initialized;

	private string? _cachedUserId;
	private UserEquipmentSet? _cached;

	public SupabaseEquipmentService(
		SupabaseClient supabase,
		IStringLocalizer<AppStrings> localizer,
		ILogger<SupabaseEquipmentService> logger)
	{
		_supabase = supabase;
		_l = localizer;
		_logger = logger;
	}

	public string? LastError { get; private set; }

	public event Action? EquipmentChanged;

	public async Task<UserEquipmentSet> GetMyEquipmentAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
	{
		// Portada y calculadoras pueden pedirlo a la vez: una sola carga.
		await _loadLock.WaitAsync(cancellationToken);
		try
		{
			LastError = null;
			var userId = await GetUserIdAsync();
			if (userId is null)
			{
				return UserEquipmentSet.Empty;
			}

			if (!forceRefresh && _cached is not null && _cachedUserId == userId)
			{
				return _cached;
			}

			var telescopes = await _supabase.From<UserTelescope>().Where(t => t.UserId == userId).Get(cancellationToken: cancellationToken);
			var eyepieces = await _supabase.From<UserEyepiece>().Where(e => e.UserId == userId).Get(cancellationToken: cancellationToken);
			var cameras = await _supabase.From<UserCamera>().Where(c => c.UserId == userId).Get(cancellationToken: cancellationToken);
			var links = await _supabase.From<UserTelescopeEyepiece>().Where(l => l.UserId == userId).Get(cancellationToken: cancellationToken);

			_cached = new UserEquipmentSet(
				telescopes?.Models ?? new List<UserTelescope>(),
				eyepieces?.Models ?? new List<UserEyepiece>(),
				cameras?.Models ?? new List<UserCamera>(),
				links?.Models ?? new List<UserTelescopeEyepiece>());
			_cachedUserId = userId;
			return _cached;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "No se pudo cargar el equipo.");
			LastError = _l["Equipment_Error_Load"];
			return _cached is not null && _cachedUserId == _supabase.Auth.CurrentUser?.Id ? _cached : UserEquipmentSet.Empty;
		}
		finally
		{
			_loadLock.Release();
		}
	}

	public Task<bool> SaveTelescopeAsync(UserTelescope telescope, CancellationToken cancellationToken = default) =>
		WriteAsync(EquipmentValidator.Validate(telescope), "Equipment_Error_Save", async userId =>
		{
			var current = await GetMyEquipmentAsync(cancellationToken: cancellationToken);
			telescope.UserId = userId;

			// El primer telescopio pasa a ser el principal.
			if (current.Telescopes.Count == 0 || current.Telescopes.All(t => t.Id == telescope.Id))
			{
				telescope.IsDefault = true;
			}

			await _supabase.From<UserTelescope>().Upsert(telescope, cancellationToken: cancellationToken);
		});

	public Task<bool> DeleteTelescopeAsync(Guid telescopeId, CancellationToken cancellationToken = default) =>
		WriteAsync(null, "Equipment_Error_Delete", async userId =>
		{
			var current = await GetMyEquipmentAsync(cancellationToken: cancellationToken);
			var wasDefault = current.Telescopes.FirstOrDefault(t => t.Id == telescopeId)?.IsDefault == true;

			// Los enlaces se borran en cascada (FK ON DELETE CASCADE).
			await _supabase.From<UserTelescope>()
				.Where(t => t.Id == telescopeId && t.UserId == userId)
				.Delete(cancellationToken: cancellationToken);

			if (wasDefault && current.Telescopes.FirstOrDefault(t => t.Id != telescopeId) is { } next)
			{
				await SetDefaultCoreAsync(next.Id, userId, cancellationToken);
			}
		});

	public Task<bool> SetDefaultTelescopeAsync(Guid telescopeId, CancellationToken cancellationToken = default) =>
		WriteAsync(null, "Equipment_Error_Save", userId => SetDefaultCoreAsync(telescopeId, userId, cancellationToken));

	public Task<bool> SaveEyepieceAsync(UserEyepiece eyepiece, IReadOnlyCollection<Guid> telescopeIds, CancellationToken cancellationToken = default) =>
		WriteAsync(EquipmentValidator.Validate(eyepiece), "Equipment_Error_Save", async userId =>
		{
			eyepiece.UserId = userId;
			await _supabase.From<UserEyepiece>().Upsert(eyepiece, cancellationToken: cancellationToken);

			var current = await GetMyEquipmentAsync(cancellationToken: cancellationToken);
			var ownTelescopes = current.Telescopes.Select(t => t.Id).ToHashSet();
			var wanted = telescopeIds.Where(ownTelescopes.Contains).ToHashSet();
			var existing = current.TelescopeIdsFor(eyepiece.Id);

			foreach (var removed in existing.Except(wanted))
			{
				await _supabase.From<UserTelescopeEyepiece>()
					.Where(l => l.TelescopeId == removed && l.EyepieceId == eyepiece.Id && l.UserId == userId)
					.Delete(cancellationToken: cancellationToken);
			}

			var added = wanted.Except(existing)
				.Select(id => new UserTelescopeEyepiece { TelescopeId = id, EyepieceId = eyepiece.Id, UserId = userId })
				.ToList();
			if (added.Count > 0)
			{
				await _supabase.From<UserTelescopeEyepiece>().Insert(added, cancellationToken: cancellationToken);
			}
		});

	public Task<bool> DeleteEyepieceAsync(Guid eyepieceId, CancellationToken cancellationToken = default) =>
		WriteAsync(null, "Equipment_Error_Delete", userId =>
			_supabase.From<UserEyepiece>()
				.Where(e => e.Id == eyepieceId && e.UserId == userId)
				.Delete(cancellationToken: cancellationToken));

	public Task<bool> SaveCameraAsync(UserCamera camera, CancellationToken cancellationToken = default) =>
		WriteAsync(EquipmentValidator.Validate(camera), "Equipment_Error_Save", userId =>
		{
			camera.UserId = userId;
			return _supabase.From<UserCamera>().Upsert(camera, cancellationToken: cancellationToken);
		});

	public Task<bool> DeleteCameraAsync(Guid cameraId, CancellationToken cancellationToken = default) =>
		WriteAsync(null, "Equipment_Error_Delete", userId =>
			_supabase.From<UserCamera>()
				.Where(c => c.Id == cameraId && c.UserId == userId)
				.Delete(cancellationToken: cancellationToken));

	private async Task SetDefaultCoreAsync(Guid telescopeId, string userId, CancellationToken cancellationToken)
	{
		var current = await GetMyEquipmentAsync(cancellationToken: cancellationToken);
		foreach (var telescope in current.Telescopes)
		{
			var shouldBeDefault = telescope.Id == telescopeId;
			if (telescope.IsDefault == shouldBeDefault)
			{
				continue;
			}

			telescope.IsDefault = shouldBeDefault;
			var id = telescope.Id;
			await _supabase.From<UserTelescope>()
				.Where(t => t.Id == id && t.UserId == userId)
				.Update(telescope, cancellationToken: cancellationToken);
		}
	}

	/// <summary>
	/// Plantilla común de escritura: valida, ejecuta, recarga la caché y avisa del cambio.
	/// </summary>
	private async Task<bool> WriteAsync(string? validationErrorKey, string errorKey, Func<string, Task> action)
	{
		if (validationErrorKey is not null)
		{
			LastError = _l[validationErrorKey];
			return false;
		}

		var success = false;
		try
		{
			LastError = null;
			var userId = await GetUserIdAsync();
			if (userId is null)
			{
				return false;
			}

			await action(userId);
			success = true;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Error al modificar el equipo.");
			LastError = _l[errorKey];
		}

		// Recargar incluso tras un fallo parcial para que la UI refleje lo que hay en BD.
		var error = LastError;
		await GetMyEquipmentAsync(forceRefresh: true);
		LastError ??= error;

		EquipmentChanged?.Invoke();
		return success;
	}

	private async Task<string?> GetUserIdAsync()
	{
		await EnsureInitializedAsync();
		var userId = _supabase.Auth.CurrentUser?.Id;
		if (string.IsNullOrEmpty(userId))
		{
			_cached = null;
			_cachedUserId = null;
			LastError = _l["Obs_Error_NotAuthenticated"];
			return null;
		}

		return userId;
	}

	private async Task EnsureInitializedAsync()
	{
		if (_initialized)
		{
			return;
		}

		await _initializeLock.WaitAsync();
		try
		{
			if (!_initialized)
			{
				await _supabase.InitializeAsync();
				_initialized = true;
			}
		}
		finally
		{
			_initializeLock.Release();
		}
	}
}
