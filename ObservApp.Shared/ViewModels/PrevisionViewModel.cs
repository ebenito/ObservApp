namespace ObservApp.Shared.ViewModels;

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Localization;
using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using AppStrings = ObservApp.Resources.Strings.App;

public partial class PrevisionViewModel : ObservableObject, IDisposable
{
	private readonly IAstronomyWeatherService _weatherService;
	private readonly ILocationStateService _locationState;
	private readonly IFavoriteLocationsService _favoriteLocationsService;
	private readonly IStringLocalizer<AppStrings> _localizer;

	[ObservableProperty]
	private double latitude;

	[ObservableProperty]
	private double longitude;

	[ObservableProperty]
	private double altitudeMeters;

	[ObservableProperty]
	private bool gpsLoading;

	[ObservableProperty]
	private string? gpsError;

	[ObservableProperty]
	private string? gpsSource;

	[ObservableProperty]
	private bool isLoading;

	[ObservableProperty]
	private string? errorMessage;

	[ObservableProperty]
	private string? warningMessage;

	[ObservableProperty]
	private ObservableCollection<FavoriteLocation> favoriteLocations = [];

	[ObservableProperty]
	private ObservableCollection<HourlyAstronomyForecast> hourlyForecast = [];

	public event Action? OnStateChanged;

	public PrevisionViewModel(
		IAstronomyWeatherService weatherService,
		ILocationStateService locationState,
		IFavoriteLocationsService favoriteLocationsService,
		IStringLocalizer<AppStrings> localizer)
	{
		_weatherService = weatherService;
		_locationState = locationState;
		_favoriteLocationsService = favoriteLocationsService;
		_localizer = localizer;
	}

	public async Task InitializeAsync()
	{
		_locationState.LocationChanged += OnLocationStateChanged;

		var favorites = await _favoriteLocationsService.GetFavoriteLocationsAsync();
		FavoriteLocations = new ObservableCollection<FavoriteLocation>(favorites ?? []);

		await _locationState.InitializeAsync();
		SyncFromLocationState();
	}

	[RelayCommand]
	private async Task RefreshAsync()
	{
		IsLoading = true;
		ErrorMessage = null;
		WarningMessage = null;
		OnStateChanged?.Invoke();

		try
		{
			var result = await _weatherService.GetForecastAsync(Latitude, Longitude);

			HourlyForecast = new ObservableCollection<HourlyAstronomyForecast>(
				result.Hourly.OrderBy(x => x.TimeUtc));

			if (!string.IsNullOrWhiteSpace(result.ErrorCode))
			{
				ErrorMessage = _localizer[result.ErrorCode];
			}

			if (!string.IsNullOrWhiteSpace(result.WarningCode))
			{
				WarningMessage = _localizer[result.WarningCode];
			}
		}
		catch (Exception)
		{
			ErrorMessage = _localizer["Forecast_Error_OpenMeteoUnavailable"];
		}
		finally
		{
			IsLoading = false;
			OnStateChanged?.Invoke();
		}
	}

	[RelayCommand]
	private async Task UseGpsAsync()
	{
		GpsLoading = true;
		GpsError = null;
		OnStateChanged?.Invoke();

		await _locationState.SetGpsLocationAsync();
		GpsError = _locationState.LastError;
		GpsLoading = false;
		SyncFromLocationState();

		await RefreshAsync();
	}

	[RelayCommand]
	private async Task SelectLocationAsync(string value)
	{
		if (string.IsNullOrWhiteSpace(value) || value == "manual")
		{
			return;
		}

		if (value == "gps")
		{
			await UseGpsAsync();
			return;
		}

		if (Guid.TryParse(value, out var id))
		{
			var favorite = FavoriteLocations.FirstOrDefault(x => x.Id == id);
			if (favorite is not null)
			{
				_locationState.SetFavoriteLocation(favorite);
				await RefreshAsync();
			}
		}
	}

	public async Task SetManualLocationAndRefreshAsync(double lat, double lon, double altMeters)
	{
		Latitude = lat;
		Longitude = lon;
		AltitudeMeters = altMeters;
		_locationState.SetManualLocation(lat, lon, altMeters,
			_localizer["Forecast_LocationManual", lat, lon].Value);
		OnStateChanged?.Invoke();
		await RefreshAsync();
	}

	private void SyncFromLocationState()
	{
		Latitude = _locationState.CurrentLocation.Latitude;
		Longitude = _locationState.CurrentLocation.Longitude;
		AltitudeMeters = _locationState.CurrentLocation.AltitudeMeters;
		GpsSource = _locationState.CurrentLocation.Label;
		OnStateChanged?.Invoke();
	}

	private void OnLocationStateChanged(object? sender, LocationStateChangedEventArgs e)
		=> SyncFromLocationState();

	public void Dispose()
	{
		_locationState.LocationChanged -= OnLocationStateChanged;
	}
}
