using ObservApp.Shared.Services;
using ObservApp.Shared.State;
using Supabase.Gotrue;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Autenticacion;

public sealed class AuthGuardSessionRestorerTests
{
	[Fact]
	public async Task EnsureAuthenticatedAsync_ReturnsTrue_WhenAlreadyAuthenticated()
	{
		var state = new AppState { IsAuthenticated = true };
		var auth = new StubAuthService { RestoreResult = false };

		var result = await AuthGuardSessionRestorer.EnsureAuthenticatedAsync(state, auth);

		Assert.True(result);
		Assert.Equal(0, auth.RestoreCalls);
	}

	[Fact]
	public async Task EnsureAuthenticatedAsync_RestoresUser_WhenSessionIsRecovered()
	{
		var user = new User { Email = "user@example.com" };
		var state = new AppState();
		var auth = new StubAuthService { RestoreResult = true, CurrentUser = user };

		var result = await AuthGuardSessionRestorer.EnsureAuthenticatedAsync(state, auth);

		Assert.True(result);
		Assert.Same(user, state.CurrentUser);
		Assert.Equal(1, auth.RestoreCalls);
	}

	[Fact]
	public async Task EnsureAuthenticatedAsync_InvokesErrorCallback_WhenRestoreThrows()
	{
		var state = new AppState();
		var auth = new StubAuthService { ThrowOnRestore = true };
		Exception? captured = null;

		var result = await AuthGuardSessionRestorer.EnsureAuthenticatedAsync(
			state,
			auth,
			ex => captured = ex);

		Assert.False(result);
		Assert.NotNull(captured);
		Assert.Equal("restore-failed", captured!.Message);
	}

	private sealed class StubAuthService : IAuthService
	{
		public string? LastError { get; set; }
		public User? CurrentUser { get; set; }
		public bool IsAuthenticated => CurrentUser is not null;
		public bool RestoreResult { get; set; }
		public bool ThrowOnRestore { get; set; }
		public int RestoreCalls { get; private set; }

		public event Action<User?>? OnAuthStateChanged;

		public Task<bool> SignUpAsync(string email, string password) => Task.FromResult(true);
		public Task<bool> LoginAsync(string email, string password) => Task.FromResult(true);
		public Task<bool> VerifyOtpAsync(string email, string code) => Task.FromResult(true);
		public Task<bool> RequestPasswordResetAsync(string email) => Task.FromResult(true);
		public Task<bool> VerifyRecoveryOtpAsync(string email, string code) => Task.FromResult(true);
		public Task<bool> UpdatePasswordAsync(string newPassword) => Task.FromResult(true);

		public Task LogoutAsync()
		{
			CurrentUser = null;
			OnAuthStateChanged?.Invoke(null);
			return Task.CompletedTask;
		}

		public Task<bool> TryRestoreSessionAsync()
		{
			RestoreCalls++;
			if (ThrowOnRestore)
			{
				throw new InvalidOperationException("restore-failed");
			}

			return Task.FromResult(RestoreResult);
		}
	}
}
