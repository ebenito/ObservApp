using ObservApp.Shared.Services;

namespace ObservApp.Services;

public sealed class MauiEclipseNotificationService : IEclipseNotificationService
{
	public bool IsSupported => false;

	public Task<bool> ScheduleAsync(IEnumerable<EclipseNotificationRequest> notifications, CancellationToken cancellationToken = default)
		=> Task.FromResult(false);
}
