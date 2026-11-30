namespace ObservApp.Shared.Services;

using ObservApp.Shared.State;

internal static class AuthGuardSessionRestorer
{
	public static async Task<bool> EnsureAuthenticatedAsync(
		AppState appState,
		IAuthService authService,
		Action<Exception>? onRestoreError = null)
	{
		if (appState.IsAuthenticated)
		{
			return true;
		}

		try
		{
			if (await authService.TryRestoreSessionAsync())
			{
				appState.CurrentUser = authService.CurrentUser;
			}
		}
		catch (Exception ex)
		{
			onRestoreError?.Invoke(ex);
		}

		return appState.IsAuthenticated;
	}
}
