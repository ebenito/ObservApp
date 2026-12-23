using Microsoft.Extensions.Localization;
using ObservApp.Shared.Services;
using ObservApp.Shared.State;
using ObservApp.Shared.ViewModels;
using Supabase.Gotrue;
using Xunit;

namespace ObservApp.Shared.Tests.ViewModels;

public sealed class AuthViewModelTests
{
	[Fact]
	public async Task SignInAsync_Success_UpdatesStateAndClearsSensitiveFields()
	{
		var auth = new StubAuthService { LoginResult = true, CurrentUser = new User { Email = "user@example.com" } };
		var state = new AppState();
		var sut = CreateViewModel(auth, state);
		sut.Email = "user@example.com";
		sut.Password = "secret";

		await sut.SignInAsync();

		Assert.Equal(("user@example.com", "secret"), auth.LastLogin);
		Assert.Same(auth.CurrentUser, state.CurrentUser);
		Assert.True(state.IsAuthenticated);
		Assert.Equal(string.Empty, sut.Email);
		Assert.Equal(string.Empty, sut.Password);
		Assert.Null(sut.ErrorMessage);
		Assert.False(sut.IsLoading);
	}

	[Fact]
	public async Task SignInAsync_Failure_UsesServiceErrorWithoutChangingState()
	{
		var auth = new StubAuthService { LoginResult = false, LastError = "Auth_Error_InvalidCredentials" };
		var state = new AppState();
		var sut = CreateViewModel(auth, state);
		sut.Email = "user@example.com";
		sut.Password = "incorrect";

		await sut.SignInAsync();

		Assert.Equal("Auth_Error_InvalidCredentials", sut.ErrorMessage);
		Assert.False(state.IsAuthenticated);
		Assert.False(sut.IsLoading);
	}

	[Fact]
	public async Task SignOutAsync_ClearsStateEvenWhenServiceRaisesEvent()
	{
		var user = new User { Email = "user@example.com" };
		var auth = new StubAuthService { CurrentUser = user };
		var state = new AppState { CurrentUser = user };
		var sut = CreateViewModel(auth, state);

		await sut.SignOutAsync();

		Assert.True(auth.LogoutCalled);
		Assert.Null(state.CurrentUser);
		Assert.False(state.IsAuthenticated);
	}

	private static AuthViewModel CreateViewModel(StubAuthService auth, AppState state)
		=> new(auth, state, new KeyLocalizer());

	private sealed class StubAuthService : IAuthService
	{
		public event Action<User?>? OnAuthStateChanged;

		public string? LastError { get; set; }
		public User? CurrentUser { get; set; }
		public bool IsAuthenticated => CurrentUser is not null;
		public bool LoginResult { get; set; }
		public bool LogoutCalled { get; private set; }
		public (string Email, string Password) LastLogin { get; private set; }

		public Task<bool> SignUpAsync(string email, string password) => Task.FromResult(true);

		public Task<bool> LoginAsync(string email, string password)
		{
			LastLogin = (email, password);
			return Task.FromResult(LoginResult);
		}

		public Task<bool> VerifyOtpAsync(string email, string code) => Task.FromResult(true);
		public Task<bool> RequestPasswordResetAsync(string email) => Task.FromResult(true);
		public Task<bool> VerifyRecoveryOtpAsync(string email, string code) => Task.FromResult(true);
		public Task<bool> UpdatePasswordAsync(string newPassword) => Task.FromResult(true);

		public Task LogoutAsync()
		{
			LogoutCalled = true;
			CurrentUser = null;
			OnAuthStateChanged?.Invoke(null);
			return Task.CompletedTask;
		}

		public Task<bool> TryRestoreSessionAsync() => Task.FromResult(false);
	}

	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(',', arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}
}
