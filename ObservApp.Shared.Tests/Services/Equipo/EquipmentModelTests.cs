using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Equipo;

public sealed class EquipmentModelTests
{
	private readonly EquipmentCatalogProvider _catalog = new();

	// ── EquipmentOptics ─────────────────────────────────────────────────────

	[Fact]
	public void Combine_WithAfov_UsesApproximation()
	{
		var telescope = new UserTelescope { ApertureMm = 200, FocalMm = 1200 };
		var eyepiece = new UserEyepiece { FocalMm = 25, AfovDeg = 52 };

		var combo = EquipmentOptics.Combine(telescope, eyepiece);

		Assert.Equal(48, combo.Magnification, 6);
		Assert.Equal(200d / 48d, combo.ExitPupilMm, 6);
		Assert.Equal(52d / 48d, combo.TrueFieldDeg, 6);
	}

	[Fact]
	public void Combine_WithFieldStop_UsesExactFormula()
	{
		var telescope = new UserTelescope { ApertureMm = 200, FocalMm = 1200 };
		var eyepiece = new UserEyepiece { FocalMm = 32, AfovDeg = 50, FieldStopMm = 27 };

		var combo = EquipmentOptics.Combine(telescope, eyepiece);

		Assert.Equal(27d / 1200d * 180d / Math.PI, combo.TrueFieldDeg, 6);
	}

	[Fact]
	public void CombineAll_SortsByMagnification()
	{
		var telescope = new UserTelescope { ApertureMm = 150, FocalMm = 750 };
		var eyepieces = new[]
		{
			new UserEyepiece { FocalMm = 6, AfovDeg = 52 },
			new UserEyepiece { FocalMm = 25, AfovDeg = 52 },
			new UserEyepiece { FocalMm = 10, AfovDeg = 52 },
		};

		var combos = EquipmentOptics.CombineAll(telescope, eyepieces);

		Assert.Equal(new[] { 30d, 75d, 125d }, combos.Select(c => c.Magnification));
	}

	[Fact]
	public void Telescope_FocalRatioAndDisplayName()
	{
		var telescope = new UserTelescope { Brand = "Celestron", Name = "NexStar 8SE", ApertureMm = 203, FocalMm = 2032 };

		Assert.Equal(2032d / 203d, telescope.GetFocalRatio(), 6);
		Assert.Equal("Celestron NexStar 8SE", telescope.GetDisplayName());
		Assert.Equal("Celestron C8", new UserTelescope { Brand = "Celestron", Name = "Celestron C8" }.GetDisplayName());
		Assert.Equal("Mi tubo", new UserTelescope { Name = "Mi tubo" }.GetDisplayName());
	}

	[Fact]
	public void Camera_SensorSizeFromPixels()
	{
		var camera = new UserCamera { PixelSizeUm = 3.76, WidthPx = 6248, HeightPx = 4176 };

		Assert.Equal(23.49, camera.GetSensorWidthMm(), 2);
		Assert.Equal(15.70, camera.GetSensorHeightMm(), 2);
	}

	[Fact]
	public void Clone_ProducesIndependentCopy()
	{
		var original = new UserTelescope { Name = "A", FocalMm = 1000 };

		var copy = original.Clone();
		copy.Name = "B";

		Assert.Equal("A", original.Name);
		Assert.Equal(original.Id, copy.Id);
	}

	// ── EquipmentFactory ────────────────────────────────────────────────────

	[Fact]
	public void FromCatalog_CopiesOpticsAndReference()
	{
		var entry = _catalog.Catalog.Telescopes.First(t => t.Id == "sky-watcher-skyliner-200p");

		var telescope = EquipmentFactory.FromCatalog(entry);

		Assert.Equal(entry.Id, telescope.CatalogId);
		Assert.Equal(200, telescope.ApertureMm);
		Assert.Equal(1200, telescope.FocalMm);
		Assert.Equal(TelescopeOpticalTypes.Dobsonian, telescope.OpticalType);
		Assert.False(telescope.IsManual);
	}

	[Fact]
	public void UpdateManualFlag_FalseWhenUnchangedCatalogItem()
	{
		var eyepiece = EquipmentFactory.FromCatalog(_catalog.Catalog.Eyepieces[0]);
		eyepiece.Name = "Renombrado"; // cambiar el nombre no lo convierte en manual

		EquipmentFactory.UpdateManualFlag(eyepiece, _catalog);

		Assert.False(eyepiece.IsManual);
	}

	[Fact]
	public void UpdateManualFlag_TrueWhenOpticsEdited()
	{
		var camera = EquipmentFactory.FromCatalog(_catalog.Catalog.Cameras[0]);
		camera.WidthPx += 10;

		EquipmentFactory.UpdateManualFlag(camera, _catalog);

		Assert.True(camera.IsManual);
	}

	[Fact]
	public void UpdateManualFlag_TrueWhenNotInCatalog()
	{
		var telescope = new UserTelescope { Name = "Casero", ApertureMm = 114, FocalMm = 900 };

		EquipmentFactory.UpdateManualFlag(telescope, _catalog);

		Assert.True(telescope.IsManual);
	}

	// ── UserEquipmentSet ────────────────────────────────────────────────────

	[Fact]
	public void DefaultTelescope_PrefersFlaggedOne()
	{
		var a = new UserTelescope { Name = "A", CreatedAt = new DateTime(2026, 1, 1) };
		var b = new UserTelescope { Name = "B", CreatedAt = new DateTime(2026, 2, 1), IsDefault = true };

		var set = new UserEquipmentSet([a, b], [], [], []);

		Assert.Same(b, set.DefaultTelescope);
		Assert.Same(b, set.Telescopes[0]);
	}

	[Fact]
	public void DefaultTelescope_FallsBackToFirst()
	{
		var a = new UserTelescope { Name = "A", CreatedAt = new DateTime(2026, 1, 1) };
		var b = new UserTelescope { Name = "B", CreatedAt = new DateTime(2026, 2, 1) };

		Assert.Same(a, new UserEquipmentSet([b, a], [], [], []).DefaultTelescope);
		Assert.Null(UserEquipmentSet.Empty.DefaultTelescope);
	}

	[Fact]
	public void EyepiecesFor_ReturnsLinkedOnes_AndSameEyepieceCanServeSeveralTelescopes()
	{
		var dobson = new UserTelescope { Name = "Dobson" };
		var mak = new UserTelescope { Name = "Mak" };
		var wide2in = new UserEyepiece { Name = "30mm 2\"", FocalMm = 30 };
		var plossl = new UserEyepiece { Name = "10mm", FocalMm = 10 };
		var links = new[]
		{
			new UserTelescopeEyepiece { TelescopeId = dobson.Id, EyepieceId = wide2in.Id },
			new UserTelescopeEyepiece { TelescopeId = dobson.Id, EyepieceId = plossl.Id },
			new UserTelescopeEyepiece { TelescopeId = mak.Id, EyepieceId = plossl.Id },
		};

		var set = new UserEquipmentSet([dobson, mak], [plossl, wide2in], [], links);

		Assert.Equal(new[] { wide2in, plossl }, set.EyepiecesFor(dobson.Id));
		Assert.Equal(new[] { plossl }, set.EyepiecesFor(mak.Id));
		Assert.Equal(new HashSet<Guid> { dobson.Id, mak.Id }, set.TelescopeIdsFor(plossl.Id));
	}

	[Fact]
	public void EyepiecesFor_WithoutLinks_ReturnsAllEyepieces()
	{
		var telescope = new UserTelescope { Name = "Nuevo" };
		var eyepieces = new[] { new UserEyepiece { FocalMm = 25 }, new UserEyepiece { FocalMm = 9 } };

		var set = new UserEquipmentSet([telescope], eyepieces, [], []);

		Assert.Equal(2, set.EyepiecesFor(telescope.Id).Count);
		Assert.Equal(2, set.EyepiecesFor(null).Count);
		Assert.Empty(set.LinkedEyepiecesFor(telescope.Id));
	}

	// ── Supabase ────────────────────────────────────────────────────────────

	[Theory]
	[InlineData("duplicate key value violates unique constraint \"ux_profiles_nick_lower\"", true)]
	[InlineData("{\"code\":\"23505\",\"message\":\"...\"}", true)]
	[InlineData("permission denied", false)]
	public void IsUniqueViolation_DetectsPostgresCode(string message, bool expected)
	{
		Assert.Equal(expected, SupabaseProfileService.IsUniqueViolation(new Exception(message)));
	}
}
