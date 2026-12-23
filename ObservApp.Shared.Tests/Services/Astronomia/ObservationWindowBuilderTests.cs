using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Astronomia;

public sealed class ObservationWindowBuilderTests
{
	[Fact]
	public void BuildFromLocalStart_DefaultDuration_ReturnsThreeHoursWindowInUtc()
	{
		var startLocal = new DateTime(2026, 12, 23, 23, 0, 0, DateTimeKind.Local);

		var window = ObservationWindowBuilder.BuildFromLocalStart(startLocal);

		Assert.Equal(DateTimeKind.Utc, window.StartUtc.Kind);
		Assert.Equal(DateTimeKind.Utc, window.EndUtc.Kind);
		Assert.Equal(TimeSpan.FromHours(3), window.Duration);
	}

	[Fact]
	public void BuildFromLocalStart_UnspecifiedKind_AssumesLocal()
	{
		var unspecified = new DateTime(2026, 12, 23, 22, 30, 0, DateTimeKind.Unspecified);
		var expectedStartUtc = DateTime.SpecifyKind(unspecified, DateTimeKind.Local).ToUniversalTime();
		var expectedEndUtc = DateTime.SpecifyKind(unspecified, DateTimeKind.Local).AddHours(2).ToUniversalTime();

		var window = ObservationWindowBuilder.BuildFromLocalStart(unspecified, 2);

		Assert.Equal(expectedStartUtc, window.StartUtc);
		Assert.Equal(expectedEndUtc, window.EndUtc);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(13)]
	public void BuildFromLocalStart_InvalidDuration_Throws(int durationHours)
	{
		var startLocal = new DateTime(2026, 12, 23, 20, 0, 0, DateTimeKind.Local);

		Assert.Throws<ArgumentOutOfRangeException>(() =>
			ObservationWindowBuilder.BuildFromLocalStart(startLocal, durationHours));
	}
}
