using System.Collections.ObjectModel;
using Microsoft.Extensions.Localization;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using ObservApp.Shared.ViewModels;
using Xunit;

namespace ObservApp.Shared.Tests.ViewModels;

public sealed class PrevisionViewModelTests
{
	[Fact]
	public async Task InitializeAsync_LoadsFavoritesAndCurrentLocation()
	{
		var locationService = new StubLocationStateService
		{
			CurrentLocation = new LocationState(40.4168, -3.7038, 667, "Madrid", LocationSourceType.Manual),
		};

		var favorites = new List<FavoriteLocation>
		{
			new() { Id = Guid.NewGuid(), Name = "Madrid", Latitude = 40.4, Longitude = -3.7, AltitudeMeters = 667 }
		};

		var sut = new PrevisionViewModel(
			new StubWeatherService(),
			locationService,
			new StubFavoriteLocationsService(favorites),
			new KeyLocalizer());

		await sut.InitializeAsync();

		Assert.True(locationService.InitializeCalled);
		Assert.Single(sut.FavoriteLocations);
		Assert.Equal(40.4168, sut.Latitude);
		Assert.Equal(-3.7038, sut.Longitude);
		Assert.Equal(667, sut.AltitudeMeters);
	}

	[Fact]
	public async Task SetManualLocationAndRefreshAsync_UsesLocalizedManualLabel()
	{
		var locationService = new StubLocationStateService();
		var sut = new PrevisionViewModel(
			new StubWeatherService(),
			locationService,
			new StubFavoriteLocationsService([]),
			new KeyLocalizer());

		await sut.SetManualLocationAndRefreshAsync(40.4168, -3.7038, 667);

		Assert.Contains("Forecast_LocationManual", locationService.CurrentLocation.Label);
	}

	[Fact]
	public async Task RefreshCommand_WhenServiceReturnsWarning_ExposesForecastAndWarning()
	{
		var service = new StubWeatherService
		{
			Result = new AstronomyForecastResult
			{
				WarningCode = "Forecast_Warning_SevenTimerUnavailable",
				Hourly =
				[
					new HourlyAstronomyForecast
					{
						TimeUtc = new DateTime(2026, 12, 23, 21, 0, 0, DateTimeKind.Utc),
						SeeingIndex = 3,
						TransparencyIndex = 3,
						AstronomyQualityScore = 55
					}
				]
			}
		};

		var sut = new PrevisionViewModel(
			service,
			new StubLocationStateService(),
			new StubFavoriteLocationsService([]),
			new KeyLocalizer());

		await sut.InitializeAsync();
		await sut.RefreshCommand.ExecuteAsync(null);

		Assert.Single(sut.HourlyForecast);
		Assert.Equal("Forecast_Warning_SevenTimerUnavailable", sut.WarningMessage);
		Assert.Null(sut.ErrorMessage);
	}

	[Fact]
	public async Task RefreshCommand_WhenServiceReturnsError_ExposesLocalizedError()
	{
		var service = new StubWeatherService
		{
			Result = new AstronomyForecastResult
			{
				ErrorCode = "Forecast_Error_OpenMeteoUnavailable",
				Hourly = []
			}
		};

		var sut = new PrevisionViewModel(
			service,
			new StubLocationStateService(),
			new StubFavoriteLocationsService([]),
			new KeyLocalizer());

		await sut.InitializeAsync();
		await sut.RefreshCommand.ExecuteAsync(null);

		Assert.Equal("Forecast_Error_OpenMeteoUnavailable", sut.ErrorMessage);
		Assert.Empty(sut.HourlyForecast);
	}

	private sealed class StubWeatherService : IAstronomyWeatherService
	{
		public AstronomyForecastResult Result { get; set; } = new();

		public Task<AstronomyForecastResult> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
			=> Task.FromResult(Result);
	}

	private sealed class StubLocationStateService : ILocationStateService
	{
		public LocationState CurrentLocation { get; set; } = new(0, 0, 0, "Manual", LocationSourceType.Manual);
		public event EventHandler<LocationStateChangedEventArgs>? LocationChanged;
		public string? LastError { get; private set; }
		public bool InitializeCalled { get; private set; }

		public Task InitializeAsync()
		{
			InitializeCalled = true;
			return Task.CompletedTask;
		}

		public void SetFavoriteLocation(FavoriteLocation favorite)
		{
			var old = CurrentLocation;
			CurrentLocation = new LocationState(favorite.Latitude, favorite.Longitude, favorite.AltitudeMeters, favorite.Name, LocationSourceType.Favorite);
			LocationChanged?.Invoke(this, new LocationStateChangedEventArgs { OldLocation = old, NewLocation = CurrentLocation });
		}

		public Task SetGpsLocationAsync() => Task.CompletedTask;

		public void SetManualLocation(double latitude, double longitude, double altitudeMeters, string label)
		{
			var old = CurrentLocation;
			CurrentLocation = new LocationState(latitude, longitude, altitudeMeters, label, LocationSourceType.Manual);
			LocationChanged?.Invoke(this, new LocationStateChangedEventArgs { OldLocation = old, NewLocation = CurrentLocation });
		}
	}

	private sealed class StubFavoriteLocationsService(List<FavoriteLocation> values) : IFavoriteLocationsService
	{
		public Task<List<FavoriteLocation>> GetFavoriteLocationsAsync() => Task.FromResult(values);

		public Task SaveFavoriteLocationAsync(FavoriteLocation location) => Task.CompletedTask;

		public Task DeleteFavoriteLocationAsync(Guid id) => Task.CompletedTask;
	}

	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(',', arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}
}
