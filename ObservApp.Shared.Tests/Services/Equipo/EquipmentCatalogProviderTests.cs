using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Equipo;

public sealed class EquipmentCatalogProviderTests
{
	private readonly EquipmentCatalogProvider _provider = new();

	[Fact]
	public void Catalog_LoadsAllSections()
	{
		Assert.NotEmpty(_provider.Catalog.Telescopes);
		Assert.NotEmpty(_provider.Catalog.Eyepieces);
		Assert.NotEmpty(_provider.Catalog.Cameras);
	}

	[Fact]
	public void Catalog_IdsAreUniqueAndNotEmpty()
	{
		AssertUnique(_provider.Catalog.Telescopes.Select(t => t.Id));
		AssertUnique(_provider.Catalog.Eyepieces.Select(e => e.Id));
		AssertUnique(_provider.Catalog.Cameras.Select(c => c.Id));
	}

	[Fact]
	public void Telescopes_HavePlausibleOptics()
	{
		Assert.All(_provider.Catalog.Telescopes, t =>
		{
			Assert.False(string.IsNullOrWhiteSpace(t.Brand));
			Assert.False(string.IsNullOrWhiteSpace(t.Name));
			Assert.Contains(t.Type, TelescopeOpticalTypes.All);
			Assert.InRange(t.ApertureMm, 20, 1000);
			Assert.InRange(t.FocalMm / t.ApertureMm, 1.5, 16);
		});
	}

	[Fact]
	public void Eyepieces_HavePlausibleOptics()
	{
		Assert.All(_provider.Catalog.Eyepieces, e =>
		{
			Assert.InRange(e.FocalMm, 1, 60);
			Assert.InRange(e.AfovDeg, 30, 120);
			Assert.True(e.BarrelIn is null or 1.25 or 2, $"{e.Id}: barril {e.BarrelIn}");
		});
	}

	[Fact]
	public void Cameras_HavePlausibleSensors()
	{
		Assert.All(_provider.Catalog.Cameras, c =>
		{
			Assert.InRange(c.PixelSizeUm, 1, 15);
			Assert.InRange(c.WidthPx, 640, 12000);
			Assert.InRange(c.HeightPx, 480, 12000);

			// Ningún sensor del catálogo supera el formato completo (≈ 36 × 24 mm, con margen).
			Assert.InRange(c.WidthPx * c.PixelSizeUm / 1000d, 1, 37);
		});
	}

	[Fact]
	public void SearchTelescopes_MatchesEveryTermIgnoringPunctuation()
	{
		var results = _provider.SearchTelescopes("skywatcher 200", 50);
		Assert.Empty(results); // "skywatcher" junto no coincide con "Sky-Watcher" (dos palabras)

		results = _provider.SearchTelescopes("sky watcher 200p", 50);
		Assert.Contains(results, t => t.Id == "sky-watcher-skyliner-200p");
		Assert.All(results, t => Assert.Equal("Sky-Watcher", t.Brand));
	}

	[Fact]
	public void SearchEyepieces_IgnoresAccentsAndCase()
	{
		var results = _provider.SearchEyepieces("OMNI PLOSSL 32", 10);

		Assert.Single(results);
		Assert.Equal("celestron-omni-plossl-32mm", results[0].Id);
	}

	[Fact]
	public void SearchCameras_EmptyQuery_ReturnsFirstItemsUpToMax()
	{
		var results = _provider.SearchCameras("  ", 5);

		Assert.Equal(5, results.Count);
		Assert.Equal(_provider.Catalog.Cameras[0].Id, results[0].Id);
	}

	[Fact]
	public void SearchCameras_NoMatch_ReturnsEmpty()
	{
		Assert.Empty(_provider.SearchCameras("inexistente xyz"));
	}

	private static void AssertUnique(IEnumerable<string> ids)
	{
		var list = ids.ToList();
		Assert.All(list, id => Assert.False(string.IsNullOrWhiteSpace(id)));
		Assert.Equal(list.Count, list.Distinct(StringComparer.Ordinal).Count());
	}
}
