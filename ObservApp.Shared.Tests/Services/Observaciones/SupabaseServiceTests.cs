using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Supabase.Postgrest.Exceptions;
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

	[Fact]
	public void TryGetPostgrestCode_WhenContentHasCode_ReturnsCode()
	{
		var method = GetTryGetPostgrestCodeMethod();
		var ex = CreatePostgrestExceptionWithContent("{\"code\":\"PGRST204\",\"message\":\"schema cache\"}");

		var code = (string?)method.Invoke(null, [ex]);

		Assert.Equal("PGRST204", code);
	}

	[Theory]
	[InlineData(2026, 12, 23, 15, 0, true)]
	[InlineData(2026, 12, 23, 16, 0, false)]
	public void IsPastOrPresent_UsesSessionDateAgainstNow(
		int year,
		int month,
		int day,
		int hour,
		int minute,
		bool expected)
	{
		var sessionDate = new DateTime(year, month, day, hour, minute, 0);
		var now = new DateTime(2026, 12, 23, 15, 30, 0);

		Assert.Equal(expected, ObservationSession.IsPastOrPresent(sessionDate, now));
	}

	[Theory]
	[InlineData(0, 1)]
	[InlineData(3, 3)]
	[InlineData(9, 5)]
	public void NormalizeConditionValue_ClampsToOneToFive(int value, int expected)
	{
		Assert.Equal(expected, ObservationSession.NormalizeConditionValue(value));
	}

	[Fact]
	public void ObservationSessionSeeingTransparency_WhenSerialized_AreIntegerColumns()
	{
		var session = new ObservationSession
		{
			Seeing = 2,
			Transparency = 4
		};

		var json = JsonSerializer.Serialize(session);

		Assert.Contains("\"Seeing\":2", json);
		Assert.Contains("\"Transparency\":4", json);
	}

	[Fact]
	public void ObservationSessionJson_WhenSerialized_DoesNotIncludeBridgeOffsetProperties()
	{
		var session = new ObservationSession
		{
			Id = Guid.NewGuid(),
			Title = "Test",
			Date = DateTime.UtcNow
		};

		var json = JsonSerializer.Serialize(session);

		Assert.DoesNotContain("DateOffset", json);
		Assert.DoesNotContain("CreatedAtOffset", json);
		Assert.DoesNotContain("UpdatedAtOffset", json);
	}

	[Fact]
	public void TryGetPostgrestCode_WhenContentIsInvalidJson_ReturnsNull()
	{
		var method = GetTryGetPostgrestCodeMethod();
		var ex = CreatePostgrestExceptionWithContent("not-json");

		var code = (string?)method.Invoke(null, [ex]);

		Assert.Null(code);
	}

	[Fact]
	public void EnsureUtcDateTime_WhenUnspecifiedFromDbAndAssumeUtc_KeepsClockValueInUtc()
	{
		var method = GetEnsureUtcDateTimeMethod();
		var unspecified = new DateTime(2026, 12, 23, 23, 0, 0, DateTimeKind.Unspecified);

		var result = (DateTime)method.Invoke(null, new object[] { unspecified, true })!;

		Assert.Equal(DateTimeKind.Utc, result.Kind);
		Assert.Equal(2026, result.Year);
		Assert.Equal(12, result.Month);
		Assert.Equal(23, result.Day);
		Assert.Equal(23, result.Hour);
		Assert.Equal(0, result.Minute);
	}

	[Fact]
	public void EnsureUtcDateTime_WhenUnspecifiedFromUiAndAssumeLocal_ConvertsToUtc()
	{
		var method = GetEnsureUtcDateTimeMethod();
		var unspecified = new DateTime(2026, 12, 23, 23, 0, 0, DateTimeKind.Unspecified);
		var expected = DateTime.SpecifyKind(unspecified, DateTimeKind.Local).ToUniversalTime();

		var result = (DateTime)method.Invoke(null, new object[] { unspecified, false })!;

		Assert.Equal(expected, result);
		Assert.Equal(DateTimeKind.Utc, result.Kind);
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

	private static MethodInfo GetEnsureUtcDateTimeMethod()
	{
		return typeof(SupabaseService).GetMethod(
			"EnsureUtcDateTime",
			BindingFlags.Static | BindingFlags.NonPublic)
			?? throw new InvalidOperationException("No se encontró EnsureUtcDateTime");
	}

	private static MethodInfo GetTryGetPostgrestCodeMethod()
	{
		return typeof(SupabaseService).GetMethod(
			"TryGetPostgrestCode",
			BindingFlags.Static | BindingFlags.NonPublic)
			?? throw new InvalidOperationException("No se encontró TryGetPostgrestCode");
	}

	private static PostgrestException CreatePostgrestExceptionWithContent(string content)
	{
		var exception = new PostgrestException("test");
		var contentField = typeof(PostgrestException).GetField("<Content>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
			?? throw new InvalidOperationException("No se encontró backing field de Content en PostgrestException");
		contentField.SetValue(exception, content);
		return exception;
	}

	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(',', arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}
}
