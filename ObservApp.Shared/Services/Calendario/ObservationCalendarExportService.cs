namespace ObservApp.Shared.Services;

using System.Globalization;
using System.Text;
using ObservApp.Shared.Models;

public sealed class ObservationCalendarExportService : IObservationCalendarExportService
{
	public string BuildIcs(IEnumerable<ObservationSession> sessions)
	{
		var sorted = sessions.OrderBy(s => s.Date).ToList();
		var sb = new StringBuilder();
		sb.AppendLine("BEGIN:VCALENDAR");
		sb.AppendLine("VERSION:2.0");
		sb.AppendLine("PRODID:-//ObservApp//Observation Sessions//ES");
		sb.AppendLine("CALSCALE:GREGORIAN");
		sb.AppendLine("METHOD:PUBLISH");

		foreach (var session in sorted)
		{
			var startUtc = ToUtc(session.Date);
			var endUtc = startUtc.AddHours(2);
			var title = Escape(string.IsNullOrWhiteSpace(session.Title) ? "ObservApp" : session.Title.Trim());
			var location = Escape(BuildLocation(session));
			var notes = Escape(session.Notes ?? string.Empty);

			sb.AppendLine("BEGIN:VEVENT");
			sb.AppendLine($"UID:{session.Id}@observapp.local");
			sb.AppendLine($"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}");
			sb.AppendLine($"DTSTART:{startUtc:yyyyMMdd'T'HHmmss'Z'}");
			sb.AppendLine($"DTEND:{endUtc:yyyyMMdd'T'HHmmss'Z'}");
			sb.AppendLine($"SUMMARY:{title}");

			if (!string.IsNullOrWhiteSpace(location))
			{
				sb.AppendLine($"LOCATION:{location}");
			}

			var description = BuildDescription(session, notes);
			if (!string.IsNullOrWhiteSpace(description))
			{
				sb.AppendLine($"DESCRIPTION:{description}");
			}

			sb.AppendLine("END:VEVENT");
		}

		sb.AppendLine("END:VCALENDAR");
		return sb.ToString();
	}

	private static DateTime ToUtc(DateTime date)
	{
		var normalized = date.Kind switch
		{
			DateTimeKind.Utc => date,
			DateTimeKind.Local => date.ToUniversalTime(),
			_ => DateTime.SpecifyKind(date, DateTimeKind.Local).ToUniversalTime()
		};

		return normalized;
	}

	private static string BuildLocation(ObservationSession session)
	{
		if (!string.IsNullOrWhiteSpace(session.LocationName))
		{
			return session.LocationName;
		}

		if (session.Latitude.HasValue && session.Longitude.HasValue)
		{
			return string.Create(CultureInfo.InvariantCulture, $"{session.Latitude.Value:F4}, {session.Longitude.Value:F4}");
		}

		return string.Empty;
	}

	private static string BuildDescription(ObservationSession session, string notes)
	{
		var details = new List<string>();

		if (!string.IsNullOrWhiteSpace(notes))
		{
			details.Add(notes);
		}

		if (session.Targets.Count > 0)
		{
			var targets = string.Join(", ", session.Targets.Where(t => !string.IsNullOrWhiteSpace(t.Name)).Select(t => t.Name.Trim()));
			if (!string.IsNullOrWhiteSpace(targets))
			{
				details.Add(Escape($"Targets: {targets}"));
			}
		}

		return string.Join("\\n", details);
	}

	private static string Escape(string value)
	{
		return value
			.Replace("\\", "\\\\", StringComparison.Ordinal)
			.Replace(";", "\\;", StringComparison.Ordinal)
			.Replace(",", "\\,", StringComparison.Ordinal)
			.Replace("\r", string.Empty, StringComparison.Ordinal)
			.Replace("\n", "\\n", StringComparison.Ordinal);
	}
}
