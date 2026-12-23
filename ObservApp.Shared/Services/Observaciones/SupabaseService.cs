namespace ObservApp.Shared.Services;

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using ObservApp.Shared.Models;
using System.Text.Json;
using Supabase;
using Supabase.Postgrest.Exceptions;
using AppStrings = ObservApp.Resources.Strings.App;

/// <summary>
/// Implementación de persistencia de sesiones de observación usando Supabase.
/// </summary>
public class SupabaseService : IObservationService
{
	private readonly Client _supabase;
	private readonly IStringLocalizer<AppStrings> _l;
	private readonly ILogger<SupabaseService> _logger;
	private readonly SemaphoreSlim _initializeLock = new(1, 1);
	private bool _initialized;
	private string? _lastError;
	private List<ObservationSession> _lastSuccessfulSessions = [];

	public string? LastError
	{
		get => _lastError;
		private set => _lastError = value;
	}

	public SupabaseService(
		Client supabase,
		IStringLocalizer<AppStrings> localizer,
		ILogger<SupabaseService> logger)
	{
		_supabase = supabase;
		_l = localizer;
		_logger = logger;
	}

	public async Task<List<ObservationSession>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		try
		{
			LastError = null;
			await EnsureInitializedAsync();

			var userId = _supabase.Auth.CurrentUser?.Id;
			if (string.IsNullOrEmpty(userId))
			{
				LastError = _l["Obs_Error_NotAuthenticated"];
				return new List<ObservationSession>();
			}

			var result = await _supabase
				.From<ObservationSession>()
				.Where(o => o.UserId == userId)
				.Get(cancellationToken: cancellationToken);

			var sessions = (result?.Models ?? new List<ObservationSession>())
				.Select(NormalizeSessionDate)
				.ToList();
			_lastSuccessfulSessions = sessions;
			return sessions;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error al cargar sesiones de observación.");
			LastError = _l["Obs_Error_Generic"];
			return _lastSuccessfulSessions.Count > 0
				? _lastSuccessfulSessions.Select(s => s).ToList()
				: new List<ObservationSession>();
		}
	}

	public async Task<ObservationSession?> GetByIdAsync(Guid id)
	{
		try
		{
			LastError = null;
			await EnsureInitializedAsync();

			var userId = _supabase.Auth.CurrentUser?.Id;
			if (string.IsNullOrEmpty(userId))
			{
				LastError = _l["Obs_Error_NotAuthenticated"];
				return null;
			}

			var result = await _supabase
				.From<ObservationSession>()
				.Where(o => o.Id == id && o.UserId == userId)
				.Single();

			if (result is null)
			{
				return null;
			}

			var normalized = NormalizeSessionDate(result);
			ReplaceCachedSession(normalized);
			return normalized;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error al obtener la sesión de observación {ObservationId}.", id);
			LastError = _l["Obs_Error_Generic"];
			return null;
		}
	}

	public async Task<bool> SaveAsync(ObservationSession session)
	{
		try
		{
			LastError = null;
			await EnsureInitializedAsync();

			var userId = _supabase.Auth.CurrentUser?.Id;
			if (string.IsNullOrEmpty(userId))
			{
				LastError = _l["Obs_Error_NotAuthenticated"];
				return false;
			}

			session.UserId = userId;
			session.Date = EnsureUtcDateTime(session.Date, assumeUnspecifiedIsUtc: false);
			session.Seeing = ObservationSession.NormalizeConditionValue(session.Seeing);
			session.Transparency = ObservationSession.NormalizeConditionValue(session.Transparency);

			if (session.Id == Guid.Empty)
			{
				session.Id = Guid.NewGuid();
			}

			var existingResult = await _supabase
				.From<ObservationSession>()
				.Where(o => o.Id == session.Id && o.UserId == userId)
				.Range(0, 0)
				.Get();

			var existing = existingResult?.Models?.FirstOrDefault();
			if (existing is not null)
			{
				await _supabase
					.From<ObservationSession>()
					.Where(o => o.Id == session.Id && o.UserId == userId)
					.Update(session);
			}
			else
			{
				await _supabase
					.From<ObservationSession>()
					.Insert(session);
			}

			ReplaceCachedSession(session);
			return true;
		}
		catch (PostgrestException ex)
		{
			var postgrestCode = TryGetPostgrestCode(ex);
			_logger.LogError(ex,
				"Error de PostgREST al guardar la sesión de observación {ObservationId}. Code={Code}, Status={Status}, Content={Content}, Reason={Reason}",
				session.Id,
				postgrestCode,
				ex.StatusCode,
				ex.Content,
				ex.Reason);
			LastError = postgrestCode switch
			{
				"PGRST204" or "42703" or "42P01" or "PGRST205" => _l["Obs_Error_DatabaseSetup"],
				"42501" or "PGRST301" => _l["Obs_Error_NotAuthenticated"],
				"23502" or "23503" or "23514" or "22P02" or "23505" => _l["Obs_Error_Generic"],
				_ => _l["Obs_Error_Generic"]
			};
			return false;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error al guardar la sesión de observación {ObservationId}.", session.Id);
			LastError = _l["Obs_Error_Generic"];
			return false;
		}
	}

	public async Task<bool> DeleteAsync(Guid id)
	{
		try
		{
			LastError = null;
			await EnsureInitializedAsync();

			var userId = _supabase.Auth.CurrentUser?.Id;
			if (string.IsNullOrEmpty(userId))
			{
				LastError = _l["Obs_Error_NotAuthenticated"];
				return false;
			}

			await _supabase
				.From<ObservationSession>()
				.Where(o => o.Id == id && o.UserId == userId)
				.Delete();

			_lastSuccessfulSessions = _lastSuccessfulSessions.Where(s => s.Id != id).ToList();
			return true;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error al eliminar la sesión de observación {ObservationId}.", id);
			LastError = _l["Obs_Error_Generic"];
			return false;
		}
	}

	private static string? TryGetPostgrestCode(PostgrestException exception)
	{
		if (string.IsNullOrWhiteSpace(exception.Content))
		{
			return null;
		}

		try
		{
			using var doc = JsonDocument.Parse(exception.Content);
			if (doc.RootElement.ValueKind == JsonValueKind.Object &&
				doc.RootElement.TryGetProperty("code", out var codeElement) &&
				codeElement.ValueKind == JsonValueKind.String)
			{
				return codeElement.GetString();
			}
		}
		catch (JsonException)
		{
		}

		return null;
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
			if (_initialized)
			{
				return;
			}

			await _supabase.InitializeAsync();
			_initialized = true;
		}
		finally
		{
			_initializeLock.Release();
		}
	}

	private static ObservationSession NormalizeSessionDate(ObservationSession session)
	{
		session.Date = EnsureUtcDateTime(session.Date, assumeUnspecifiedIsUtc: true);
		session.Seeing = ObservationSession.NormalizeConditionValue(session.Seeing);
		session.Transparency = ObservationSession.NormalizeConditionValue(session.Transparency);
		return session;
	}

	private static DateTime EnsureUtcDateTime(DateTime value, bool assumeUnspecifiedIsUtc)
	{
		var offset = value.Kind switch
		{
			DateTimeKind.Utc => new DateTimeOffset(value, TimeSpan.Zero),
			DateTimeKind.Local => new DateTimeOffset(value),
			_ => assumeUnspecifiedIsUtc
				? new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc), TimeSpan.Zero)
				: new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Local))
		};

		return offset.UtcDateTime;
	}

	private void ReplaceCachedSession(ObservationSession session)
	{
		var normalized = NormalizeSessionDate(session);
		var existingIndex = _lastSuccessfulSessions.FindIndex(s => s.Id == normalized.Id);
		if (existingIndex >= 0)
		{
			_lastSuccessfulSessions[existingIndex] = normalized;
			return;
		}

		_lastSuccessfulSessions.Add(normalized);
	}
}
