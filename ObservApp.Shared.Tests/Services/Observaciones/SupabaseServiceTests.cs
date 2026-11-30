using System.Reflection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Observaciones;

public sealed class SupabaseServiceTests
{
	[Fact]
	public async Task GetAllAsync_WhenNotAuthenticated_ReturnsEmptyAndLocalizedError()
	{
		var sut = CreateService();
		MarkInitialized(sut);

		var result = await sut.GetAllAsync(Xunit.TestContext.Current.CancellationToken);

		Assert.Empty(result);
		Assert.Equal("Obs_Error_NotAuthenticated", sut.LastError);
	}

	[Fact]
	public async Task GetByIdAsync_WhenNotAuthenticated_ReturnsNullAndLocalizedError()
	{
		var sut = CreateService();
		MarkInitialized(sut);

		var result = await sut.GetByIdAsync(Guid.NewGuid());

		Assert.Null(result);
		Assert.Equal("Obs_Error_NotAuthenticated", sut.LastError);
	}

	[Fact]
	public async Task SaveAsync_WhenNotAuthenticated_ReturnsFalseAndLocalizedError()
	{
		var sut = CreateService();
		MarkInitialized(sut);
		var session = new ObservationSession { Title = "Test" };

		var saved = await sut.SaveAsync(session);

		Assert.False(saved);
		Assert.Equal("Obs_Error_NotAuthenticated", sut.LastError);
	}

	[Fact]
	public async Task DeleteAsync_WhenNotAuthenticated_ReturnsFalseAndLocalizedError()
	{
		var sut = CreateService();
		MarkInitialized(sut);

		var deleted = await sut.DeleteAsync(Guid.NewGuid());

		Assert.False(deleted);
		Assert.Equal("Obs_Error_NotAuthenticated", sut.LastError);
	}

	private static SupabaseService CreateService()
	{
		var options = new Supabase.SupabaseOptions
		{
			AutoRefreshToken = false,
			AutoConnectRealtime = false,
			SessionHandler = Supabase.Gotrue.SessionPersistence.Disabled,
		};

		var client = new Supabase.Client("https://example.com", "anon-key", options);
		return new SupabaseService(client, new KeyLocalizer(), NullLogger<SupabaseService>.Instance);
	}

	private static void MarkInitialized(SupabaseService service)
	{
		var field = typeof(SupabaseService).GetField("_initialized", BindingFlags.Instance | BindingFlags.NonPublic);
		field!.SetValue(service, true);
	}

	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(',', arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}
}
