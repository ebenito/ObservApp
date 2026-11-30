namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

/// <summary>
/// Convierte entradas del catálogo local en equipo del usuario, copiando los datos ópticos.
/// </summary>
public static class EquipmentFactory
{
	public static UserTelescope FromCatalog(TelescopeCatalogEntry entry) => new()
	{
		CatalogId = entry.Id,
		Brand = entry.Brand,
		Name = entry.Name,
		OpticalType = entry.Type,
		ApertureMm = entry.ApertureMm,
		FocalMm = entry.FocalMm,
		IsManual = false
	};

	public static UserEyepiece FromCatalog(EyepieceCatalogEntry entry) => new()
	{
		CatalogId = entry.Id,
		Brand = entry.Brand,
		Name = entry.Name,
		FocalMm = entry.FocalMm,
		AfovDeg = entry.AfovDeg,
		FieldStopMm = entry.FieldStopMm,
		BarrelIn = entry.BarrelIn,
		IsManual = false
	};

	/// <summary>
	/// Recalcula <see cref="UserTelescope.IsManual"/>: es manual si no viene del catálogo o si el
	/// usuario cambió sus datos ópticos (ya no coinciden con la entrada del catálogo).
	/// </summary>
	public static void UpdateManualFlag(UserTelescope telescope, IEquipmentCatalogProvider catalog)
	{
		var entry = catalog.Catalog.Telescopes.FirstOrDefault(t => t.Id == telescope.CatalogId);
		telescope.IsManual = entry is null ||
			!Same(entry.ApertureMm, telescope.ApertureMm) ||
			!Same(entry.FocalMm, telescope.FocalMm);
	}

	public static void UpdateManualFlag(UserEyepiece eyepiece, IEquipmentCatalogProvider catalog)
	{
		var entry = catalog.Catalog.Eyepieces.FirstOrDefault(e => e.Id == eyepiece.CatalogId);
		eyepiece.IsManual = entry is null ||
			!Same(entry.FocalMm, eyepiece.FocalMm) ||
			!Same(entry.AfovDeg, eyepiece.AfovDeg);
	}

	public static void UpdateManualFlag(UserCamera camera, IEquipmentCatalogProvider catalog)
	{
		var entry = catalog.Catalog.Cameras.FirstOrDefault(c => c.Id == camera.CatalogId);
		camera.IsManual = entry is null ||
			!Same(entry.PixelSizeUm, camera.PixelSizeUm) ||
			entry.WidthPx != camera.WidthPx ||
			entry.HeightPx != camera.HeightPx;
	}

	private static bool Same(double a, double b) => Math.Abs(a - b) < 1e-6;

	public static UserCamera FromCatalog(CameraCatalogEntry entry) => new()
	{
		CatalogId = entry.Id,
		Brand = entry.Brand,
		Name = entry.Name,
		PixelSizeUm = entry.PixelSizeUm,
		WidthPx = entry.WidthPx,
		HeightPx = entry.HeightPx,
		IsColor = entry.IsColor,
		IsManual = false
	};
}
