using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Supabase;
using Supabase.Gotrue;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Observaciones;

public sealed class SupabaseServiceAuthenticatedIntegrationTests
{
	[Fact]
	public async Task RoundTrip_SaveGetDelete_WorksWithAuthenticatedUser_WhenEnvIsConfigured()
	{
		var url = Environment.GetEnvironmentVariable("SUPABASE_URL");
		var anonKey = Environment.GetEnvironmentVariable("SUPABASE_ANON_KEY");
		var email = Environment.GetEnvironmentVariable("OBSAPP_TEST_EMAIL");
		var password = Environment.GetEnvironmentVariable("OBSAPP_TEST_PASSWORD");

		if (string.IsNullOrWhiteSpace(url) ||
			string.IsNullOrWhiteSpace(anonKey) ||
			string.IsNullOrWhiteSpace(email) ||
			string.IsNullOrWhiteSpace(password))
		{
			// Sin credenciales explícitas el test se marca como omitido (no "passed"
			// en silencio), así que en CI se ve claramente que no se ha ejecutado.
			Assert.Skip("Requiere SUPABASE_URL, SUPABASE_ANON_KEY, OBSAPP_TEST_EMAIL y OBSAPP_TEST_PASSWORD");
		}

		var client = new Supabase.Client(url, anonKey, new SupabaseOptions
		{
			AutoRefreshToken = false,
			AutoConnectRealtime = false,
			SessionHandler = SessionPersistence.Disabled
		});

		await client.InitializeAsync();
		var session = await client.Auth.SignInWithPassword(email, password);
		Assert.NotNull(session?.User);

		var service = new SupabaseService(client, new KeyLocalizer(), NullLogger<SupabaseService>.Instance);

		var observation = new ObservationSession
		{
			Id = Guid.NewGuid(),
			Date = DateTime.Now,
			Title = "integration-test-session",
			Notes = "created by integration test",
			Latitude = 40.1,
			Longitude = -3.1,
			Seeing = SeeingCondition.Good,
			Transparency = TransparencyCondition.Good
		};

		var saved = await service.SaveAsync(observation);
		Assert.True(saved);

		var loaded = await service.GetByIdAsync(observation.Id);
		Assert.NotNull(loaded);
		Assert.Equal(observation.Title, loaded!.Title);

		var deleted = await service.DeleteAsync(observation.Id);
		Assert.True(deleted);
	}

	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(',', arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}
}
