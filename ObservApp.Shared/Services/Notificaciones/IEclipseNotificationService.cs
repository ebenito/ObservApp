namespace ObservApp.Shared.Services;

public readonly record struct EclipseNotificationRequest(DateTime UtcTime, string Title, string Body);

public interface IEclipseNotificationService
{
	bool IsSupported { get; }
	Task<bool> ScheduleAsync(IEnumerable<EclipseNotificationRequest> notifications, CancellationToken cancellationToken = default);
}
