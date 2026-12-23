namespace ObservApp.Shared.Tests.Services.Astronomia;

using ObservApp.Shared.Models.PageModels;
using ObservApp.Shared.Services;
using Xunit;

public sealed class ObservationSuggestionsServiceTests
{
	[Fact]
	public async Task GetSuggestionsAsync_RespectsTypeAndTotalCaps()
	{
		var catalog = new List<DsoEntry>
		{
			new("G1", "Gal-1", "Test", "Galaxy", "🌌", 0, 90, 2, ""),
			new("G2", "Gal-2", "Test", "Galaxy", "🌌", 10, 90, 2, ""),
			new("G3", "Gal-3", "Test", "Galaxy", "🌌", 20, 90, 2, ""),
			new("G4", "Gal-4", "Test", "Galaxy", "🌌", 30, 90, 2, ""),
			new("G5", "Gal-5", "Test", "Galaxy", "🌌", 40, 90, 2, ""),
			new("G6", "Gal-6", "Test", "Galaxy", "🌌", 50, 90, 2, ""),
			new("D1", "Double-1", "Test", "DoubleStar", "⭐", 60, 90, 2, ""),
			new("D2", "Double-2", "Test", "DoubleStar", "⭐", 70, 90, 2, ""),
			new("N1", "Neb-1", "Test", "Nebula", "🌌", 80, 90, 2, ""),
			new("N2", "Neb-2", "Test", "Nebula", "🌌", 90, 90, 2, "")
		};

		var service = new ObservationSuggestionsService(new FakeDsoCatalogProvider(catalog));

		var suggestions = await service.GetSuggestionsAsync(
			localStart: new DateTime(2026, 8, 15, 22, 0, 0, DateTimeKind.Local),
			latitude: 40.4,
			longitude: -3.7,
			altitudeMeters: 650,
			cancellationToken: TestContext.Current.CancellationToken);

		Assert.True(suggestions.Count <= 10);
		Assert.True(suggestions.Count(s => s.Name.StartsWith("Gal-", StringComparison.Ordinal)) <= 4);
		Assert.DoesNotContain(suggestions, s => s.Name is "Saturno" or "Urano" or "Neptuno");
	}

	[Fact]
	public async Task GetSuggestionsAsync_AlwaysKeepsPriorityIdsWhenVisible()
	{
		var catalog = new List<DsoEntry>
		{
			new("M13", "M13 Priority", "Hercules", "GlobularCluster", "🌌", 16, 90, 99, ""),
			new("X1", "Regular", "Test", "Galaxy", "🌌", 12, 90, 4, "")
		};

		var service = new ObservationSuggestionsService(new FakeDsoCatalogProvider(catalog));

		var suggestions = await service.GetSuggestionsAsync(
			localStart: new DateTime(2026, 8, 15, 22, 0, 0, DateTimeKind.Local),
			latitude: 40.4,
			longitude: -3.7,
			altitudeMeters: 650,
			cancellationToken: TestContext.Current.CancellationToken);

		Assert.Contains(suggestions, s => s.Name == "M13 Priority");
	}

	private sealed class FakeDsoCatalogProvider : IDsoCatalogProvider
	{
		public FakeDsoCatalogProvider(IReadOnlyList<DsoEntry> catalog)
		{
			Catalog = catalog;
		}

		public IReadOnlyList<DsoEntry> Catalog { get; }
	}
}
