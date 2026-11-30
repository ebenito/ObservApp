using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using ObservApp.Shared.ViewModels;
using Xunit;

namespace ObservApp.Shared.Tests.ViewModels;

public sealed class HistorialViewModelTests
{
	[Fact]
	public async Task LoadSessionsAsync_OrdersByDateDesc()
	{
		var older = NewSession(2026, 1, 1);
		var newer = NewSession(2026, 6, 1);
		var middle = NewSession(2026, 3, 1);
		var service = new StubObservationService
		{
			SessionsToReturn = [older, newer, middle],
		};
		var sut = new HistorialViewModel(service);

		await sut.LoadSessionsAsync(Xunit.TestContext.Current.CancellationToken);

		Assert.False(sut.IsBusy);
		Assert.Null(sut.ErrorMessage);
		Assert.Equal([newer.Id, middle.Id, older.Id], sut.Sessions.Select(x => x.Id).ToArray());
	}

	[Fact]
	public async Task DeleteSessionAsync_RemovesItem_WhenServiceSucceeds()
	{
		var session = NewSession(2026, 6, 1);
		var service = new StubObservationService { DeleteResult = true };
		var sut = new HistorialViewModel(service)
		{
			Sessions = [session],
		};

		await sut.DeleteSessionAsync(session);

		Assert.Empty(sut.Sessions);
		Assert.False(sut.IsBusy);
		Assert.Null(sut.ErrorMessage);
	}

	[Fact]
	public async Task DeleteSessionAsync_SetsServiceError_WhenDeleteFails()
	{
		var session = NewSession(2026, 6, 1);
		var service = new StubObservationService
		{
			DeleteResult = false,
			LastError = "Obs_Error_NotAuthenticated",
		};
		var sut = new HistorialViewModel(service)
		{
			Sessions = [session],
		};

		await sut.DeleteSessionAsync(session);

		Assert.Single(sut.Sessions);
		Assert.Equal("Obs_Error_NotAuthenticated", sut.ErrorMessage);
	}

	private static ObservationSession NewSession(int year, int month, int day) => new()
	{
		Id = Guid.NewGuid(),
		Date = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc),
		Title = $"S-{year}-{month}-{day}",
	};

	private sealed class StubObservationService : IObservationService
	{
		public List<ObservationSession> SessionsToReturn { get; set; } = [];
		public bool DeleteResult { get; set; } = true;
		public string? LastError { get; set; }

		public Task<List<ObservationSession>> GetAllAsync(CancellationToken cancellationToken = default)
			=> Task.FromResult(SessionsToReturn);

		public Task<ObservationSession?> GetByIdAsync(Guid id)
			=> Task.FromResult<ObservationSession?>(SessionsToReturn.FirstOrDefault(x => x.Id == id));

		public Task<bool> SaveAsync(ObservationSession session) => Task.FromResult(true);

		public Task<bool> DeleteAsync(Guid id) => Task.FromResult(DeleteResult);
	}
}
