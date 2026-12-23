namespace ObservApp.Web.Services;

using ObservApp.Shared.Models;
using ObservApp.Shared.Services;

/// <summary>Stub de <see cref="IProfileService"/> para el prerender SSR. No accede a Supabase.</summary>
public sealed class SsrProfileService : IProfileService
{
	public string? LastError => null;

	public event Action? ProfileChanged
	{
		add { }
		remove { }
	}

	public Task<UserProfile?> GetMyProfileAsync(bool forceRefresh = false, CancellationToken cancellationToken = default) =>
		Task.FromResult<UserProfile?>(null);

	public Task<bool?> IsNickAvailableAsync(string nick, CancellationToken cancellationToken = default) =>
		Task.FromResult<bool?>(null);

	public Task<UserProfile?> SaveMyProfileAsync(string nick, string avatarId, CancellationToken cancellationToken = default) =>
		Task.FromResult<UserProfile?>(null);
}
