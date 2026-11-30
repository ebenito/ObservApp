using System.Reflection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Services;
using Supabase.Gotrue;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Autenticacion;

public sealed class AuthServiceSessionTests
{
	[Fact]
	public async Task TryRestoreSessionAsync_WhenSessionStoreLoadFails_ReturnsFalseAndClearsStore()
	{
		var store = new ThrowOnLoadSessionStore();
		var auth = CreateService(store);
		MarkInitialized(auth);

		var restored = await auth.TryRestoreSessionAsync();

		Assert.False(restored);
		Assert.Equal("Auth_Error_Generic", auth.LastError);
		Assert.True(store.ClearCalled);
	}

	private static AuthService CreateService(IAuthSessionStore store)
	{
		var options = new Supabase.SupabaseOptions
		{
			AutoRefreshToken = false,
			AutoConnectRealtime = false,
			SessionHandler = SessionPersistence.Disabled,
		};

		var client = new Supabase.Client("https://example.com", "anon-key", options);
		return new AuthService(client, store, new KeyLocalizer(), NullLogger<AuthService>.Instance);
	}

	private static void MarkInitialized(AuthService service)
	{
		var field = typeof(AuthService).GetField("_initialized", BindingFlags.Instance | BindingFlags.NonPublic);
		field!.SetValue(service, true);
	}

	private sealed class ThrowOnLoadSessionStore : IAuthSessionStore
	{
		public bool ClearCalled { get; private set; }

		public Task SaveAsync(string accessToken, string refreshToken) => Task.CompletedTask;

		public Task<(string? AccessToken, string? RefreshToken)> LoadAsync()
			=> throw new InvalidOperationException("store-failure");

		public Task ClearAsync()
		{
			ClearCalled = true;
			return Task.CompletedTask;
		}
	}

	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(',', arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}
}
