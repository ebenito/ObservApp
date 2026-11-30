using ObservApp.Shared.Services;

namespace ObservApp.Web.Services;

public sealed class SsrEclipseNotificationService : IEclipseNotificationService
{
	public bool IsSupported => false;

	public Task<bool> ScheduleAsync(IEnumerable<EclipseNotificationRequest> notifications, CancellationToken cancellationToken = default)
		=> Task.FromResult(false);
}
