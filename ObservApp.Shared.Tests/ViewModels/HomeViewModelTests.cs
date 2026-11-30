using Microsoft.Extensions.Logging.Abstractions;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using ObservApp.Shared.State;
using ObservApp.Shared.ViewModels;
using Xunit;

namespace ObservApp.Shared.Tests.ViewModels;

public sealed class HomeViewModelTests
{
	[Fact]
	public async Task InitializeAsync_LoadsFavoritesAndLocationState()
	{
		var locationService = new StubLocationStateService
		{
			CurrentLocation = new LocationState(40.4168, -3.7038, 667, "Madrid", LocationSourceType.Manual),
		};
		var favorites = new List<FavoriteLocation>
		{
			new() { Id = Guid.NewGuid(), Name = "Madrid", Latitude = 40.4, Longitude = -3.7, AltitudeMeters = 667 },
		};
		var favoriteService = new StubFavoriteLocationsService(favorites);
		var obs = new StubObservationService();
		var appState = new AppState { IsAuthenticated = false };
		var sut = new HomeViewModel(locationService, favoriteService, obs, appState, NullLogger<HomeViewModel>.Instance);

		await sut.InitializeAsync();

		Assert.True(locationService.InitializeCalled);
		Assert.Single(sut.FavoriteLocations);
		Assert.Equal(40.4168, sut.Latitude);
		Assert.Equal(-3.7038, sut.Longitude);
		Assert.Equal(667, sut.AltitudeMeters);
		Assert.Equal("Madrid", sut.LocationLabel);
	}

	[Fact]
	public async Task LoadRecentSessionsAsync_WhenAuthenticated_ShowsTop3Newest()
	{
		var locationService = new StubLocationStateService();
		var favoriteService = new StubFavoriteLocationsService([]);
		var sessions = new List<ObservationSession>
		{
			NewSession(2026, 1, 1),
			NewSession(2026, 2, 1),
			NewSession(2026, 3, 1),
			NewSession(2026, 4, 1),
		};
		var obs = new StubObservationService { SessionsToReturn = sessions };
		var appState = new AppState { IsAuthenticated = true };
		var sut = new HomeViewModel(locationService, favoriteService, obs, appState, NullLogger<HomeViewModel>.Instance);

		await sut.LoadRecentSessionsAsync();

		Assert.True(sut.ShowRecentSessions);
		Assert.Equal(4, sut.SessionCount);
		Assert.Equal(3, sut.RecentSessions.Count);
		Assert.Equal([4, 3, 2], sut.RecentSessions.Select(x => x.Date.Month).ToArray());
	}

	[Fact]
	public async Task LoadRecentSessionsAsync_WhenNotAuthenticated_DoesNotQueryService()
	{
		var locationService = new StubLocationStateService();
		var favoriteService = new StubFavoriteLocationsService([]);
		var obs = new StubObservationService();
		var appState = new AppState { IsAuthenticated = false };
		var sut = new HomeViewModel(locationService, favoriteService, obs, appState, NullLogger<HomeViewModel>.Instance);

		await sut.LoadRecentSessionsAsync();

		Assert.Equal(0, obs.GetAllCalls);
		Assert.False(sut.ShowRecentSessions);
		Assert.Empty(sut.RecentSessions);
		Assert.Equal(0, sut.SessionCount);
	}

	private static ObservationSession NewSession(int year, int month, int day) => new()
	{
		Id = Guid.NewGuid(),
		Date = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc),
		Title = $"S-{year}-{month}-{day}",
	};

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
			var previous = CurrentLocation;
			CurrentLocation = new LocationState(favorite.Latitude, favorite.Longitude, favorite.AltitudeMeters, favorite.Name, LocationSourceType.Favorite);
			LocationChanged?.Invoke(this, new LocationStateChangedEventArgs { OldLocation = previous, NewLocation = CurrentLocation });
		}

		public Task SetGpsLocationAsync() => Task.CompletedTask;

		public void SetManualLocation(double latitude, double longitude, double altitudeMeters, string label)
		{
			var previous = CurrentLocation;
			CurrentLocation = new LocationState(latitude, longitude, altitudeMeters, label, LocationSourceType.Manual);
			LocationChanged?.Invoke(this, new LocationStateChangedEventArgs { OldLocation = previous, NewLocation = CurrentLocation });
		}
	}

	private sealed class StubFavoriteLocationsService(List<FavoriteLocation> values) : IFavoriteLocationsService
	{
		public Task<List<FavoriteLocation>> GetFavoriteLocationsAsync() => Task.FromResult(values);

		public Task SaveFavoriteLocationAsync(FavoriteLocation location) => Task.CompletedTask;

		public Task DeleteFavoriteLocationAsync(Guid id) => Task.CompletedTask;
	}

	private sealed class StubObservationService : IObservationService
	{
		public List<ObservationSession> SessionsToReturn { get; set; } = [];
		public string? LastError { get; set; }
		public int GetAllCalls { get; private set; }

		public Task<List<ObservationSession>> GetAllAsync(CancellationToken cancellationToken = default)
		{
			GetAllCalls++;
			return Task.FromResult(SessionsToReturn);
		}

		public Task<ObservationSession?> GetByIdAsync(Guid id)
			=> Task.FromResult<ObservationSession?>(SessionsToReturn.FirstOrDefault(x => x.Id == id));

		public Task<bool> SaveAsync(ObservationSession session) => Task.FromResult(true);

		public Task<bool> DeleteAsync(Guid id) => Task.FromResult(true);
	}
}
