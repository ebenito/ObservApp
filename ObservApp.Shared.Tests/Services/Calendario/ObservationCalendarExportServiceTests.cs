using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Calendario;

public sealed class ObservationCalendarExportServiceTests
{
	[Fact]
	public void BuildIcs_WithTwoSessions_ContainsCalendarAndEvents()
	{
		var service = new ObservationCalendarExportService();
		var sessions = new[]
		{
			new ObservationSession
			{
				Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
				Title = "M42 Session",
				Date = new DateTime(2026, 12, 1, 21, 0, 0, DateTimeKind.Local),
				LocationName = "Teide",
				Notes = "Clear sky"
			},
			new ObservationSession
			{
				Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
				Title = "M31 Session",
				Date = new DateTime(2026, 12, 2, 22, 30, 0, DateTimeKind.Local),
				Latitude = 40.4168,
				Longitude = -3.7038
			}
		};

		var ics = service.BuildIcs(sessions);

		Assert.Contains("BEGIN:VCALENDAR", ics);
		Assert.Contains("END:VCALENDAR", ics);
		Assert.Equal(2, CountOccurrences(ics, "BEGIN:VEVENT"));
		Assert.Contains("SUMMARY:M42 Session", ics);
		Assert.Contains("LOCATION:Teide", ics);
		Assert.Contains("SUMMARY:M31 Session", ics);
	}

	[Fact]
	public void BuildIcs_EscapesSpecialCharacters()
	{
		var service = new ObservationCalendarExportService();
		var session = new ObservationSession
		{
			Id = Guid.NewGuid(),
			Title = "M13, Great; Cluster",
			Date = new DateTime(2026, 11, 30, 21, 0, 0, DateTimeKind.Utc),
			Notes = "Line 1\nLine 2"
		};

		var ics = service.BuildIcs([session]);

		Assert.Contains("SUMMARY:M13\\, Great\\; Cluster", ics);
		Assert.Contains("Line 1\\nLine 2", ics);
	}

	private static int CountOccurrences(string text, string value)
	{
		var count = 0;
		var index = 0;

		while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
		{
			count++;
			index += value.Length;
		}

		return count;
	}
}
