namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

public interface IObservationCalendarExportService
{
	string BuildIcs(IEnumerable<ObservationSession> sessions);
}
