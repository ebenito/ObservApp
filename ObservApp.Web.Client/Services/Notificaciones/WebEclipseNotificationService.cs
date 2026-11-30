using Microsoft.JSInterop;
using ObservApp.Shared.Services;

namespace ObservApp.Web.Client.Services;

public sealed class WebEclipseNotificationService : IEclipseNotificationService
{
	private readonly IJSRuntime _js;

	public WebEclipseNotificationService(IJSRuntime js)
	{
		_js = js;
	}

	public bool IsSupported => true;

	public async Task<bool> ScheduleAsync(IEnumerable<EclipseNotificationRequest> notifications, CancellationToken cancellationToken = default)
	{
		try
		{
			var payload = notifications
				.Where(n => n.UtcTime > DateTime.UtcNow)
				.Select(n => new
				{
					utcIso = n.UtcTime.ToString("O"),
					title = n.Title,
					body = n.Body
				})
				.ToArray();

			if (payload.Length == 0)
			{
				return false;
			}

			return await _js.InvokeAsync<bool>("observApp.eclipseNotifications.schedule", cancellationToken, payload);
		}
		catch
		{
			return false;
		}
	}
}
