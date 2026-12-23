namespace ObservApp.Shared.Services;

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ObservApp.Shared.Models;
using ObservApp.Shared.State;
using Supabase.Gotrue;
using AppStrings = ObservApp.Resources.Strings.App;
using SupabaseClient = Supabase.Client;

/// <summary>
/// Implementación de <see cref="IProfileService"/> sobre la tabla <c>profiles</c>.
/// Común a MAUI y Web.
/// </summary>
public sealed class SupabaseProfileService : IProfileService
{
	private readonly SupabaseClient _supabase;
	private readonly AppState _appState;
	private readonly IStringLocalizer<AppStrings> _l;
	private readonly ILogger<SupabaseProfileService> _logger;
	private readonly SemaphoreSlim _initializeLock = new(1, 1);
	private bool _initialized;

	private string? _cachedUserId;
	private UserProfile? _cachedProfile;

	public SupabaseProfileService(
		SupabaseClient supabase,
		AppState appState,
		IStringLocalizer<AppStrings> localizer,
		ILogger<SupabaseProfileService> logger)
	{
		_supabase = supabase;
		_appState = appState;
		_l = localizer;
		_logger = logger;
	}

	public string? LastError { get; private set; }

	public event Action? ProfileChanged;

	public async Task<UserProfile?> GetMyProfileAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
	{
		try
		{
			LastError = null;
			var userId = await GetUserIdAsync();
			if (userId is null)
			{
				return null;
			}

			if (!forceRefresh && _cachedUserId == userId)
			{
				return _cachedProfile;
			}

			var response = await _supabase
				.From<UserProfile>()
				.Where(p => p.UserId == userId)
				.Get(cancellationToken: cancellationToken);

			_cachedProfile = response?.Models.FirstOrDefault();
			_cachedUserId = userId;
			return _cachedProfile;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "No se pudo cargar el perfil.");
			LastError = _l["Profile_Error_Load"];
			return null;
		}
	}

	public async Task<bool?> IsNickAvailableAsync(string nick, CancellationToken cancellationToken = default)
	{
		try
		{
			LastError = null;
			if (await GetUserIdAsync() is null)
			{
				return null;
			}

			return await _supabase.Rpc<bool>(
				"is_nick_available",
				new Dictionary<string, object> { ["p_nick"] = EquipmentValidator.NormalizeNick(nick) });
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "No se pudo comprobar el nick.");
			LastError = _l["Profile_Error_Load"];
			return null;
		}
	}

	public async Task<UserProfile?> SaveMyProfileAsync(string nick, string avatarId, CancellationToken cancellationToken = default)
	{
		var normalized = EquipmentValidator.NormalizeNick(nick);
		if (EquipmentValidator.ValidateNick(normalized) is { } validationKey)
		{
			LastError = _l[validationKey, EquipmentValidator.NickMinLength, EquipmentValidator.NickMaxLength];
			return null;
		}

		try
		{
			LastError = null;
			var userId = await GetUserIdAsync();
			if (userId is null)
			{
				return null;
			}

			var existing = await GetMyProfileAsync(forceRefresh: true, cancellationToken);
			var now = DateTime.UtcNow;
			var profile = new UserProfile
			{
				UserId = userId,
				Email = _supabase.Auth.CurrentUser?.Email ?? existing?.Email ?? string.Empty,
				Nick = normalized,
				AvatarId = AvatarCatalog.Get(avatarId).Id,
				CreatedAt = existing?.CreatedAt ?? now,
				UpdatedAt = now
			};

			await _supabase.From<UserProfile>().Upsert(profile, cancellationToken: cancellationToken);

			_cachedProfile = profile;
			_cachedUserId = userId;

			await SyncDisplayNameAsync(normalized);
			ProfileChanged?.Invoke();
			return profile;
		}
		catch (Exception ex) when (IsUniqueViolation(ex))
		{
			LastError = _l["Profile_Error_NickTaken"];
			return null;
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "No se pudo guardar el perfil.");
			LastError = _l["Profile_Error_Save"];
			return null;
		}
	}

	/// <summary>
	/// Copia el nick en <c>user_metadata.display_name</c> para que el menú y la portada lo
	/// muestren también en futuras sesiones. Si falla, el perfil ya está guardado: solo se registra.
	/// </summary>
	private async Task SyncDisplayNameAsync(string nick)
	{
		_appState.UserDisplayName = nick;

		try
		{
			await _supabase.Auth.Update(new UserAttributes
			{
				Data = new Dictionary<string, object> { ["display_name"] = nick }
			});
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "No se pudo sincronizar display_name con el nick.");
		}
	}

	internal static bool IsUniqueViolation(Exception ex) =>
		ex.Message.Contains("23505", StringComparison.Ordinal) ||
		ex.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase);

	private async Task<string?> GetUserIdAsync()
	{
		await EnsureInitializedAsync();
		var userId = _supabase.Auth.CurrentUser?.Id;
		if (string.IsNullOrEmpty(userId))
		{
			_cachedUserId = null;
			_cachedProfile = null;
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
