namespace ObservApp.Shared.Models;

/// <summary>Contenido de <c>Resources/equipment-catalog.json</c>.</summary>
public sealed class EquipmentCatalog
{
	public List<TelescopeCatalogEntry> Telescopes { get; set; } = new();

	public List<EyepieceCatalogEntry> Eyepieces { get; set; } = new();

	public List<CameraCatalogEntry> Cameras { get; set; } = new();
}

/// <summary>Telescopio del catálogo local.</summary>
public sealed class TelescopeCatalogEntry
{
	public string Id { get; set; } = string.Empty;
	public string Brand { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Type { get; set; } = string.Empty;
	public double ApertureMm { get; set; }
	public double FocalMm { get; set; }
}

/// <summary>Ocular del catálogo local.</summary>
public sealed class EyepieceCatalogEntry
{
	public string Id { get; set; } = string.Empty;
	public string Brand { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public double FocalMm { get; set; }
	public double AfovDeg { get; set; }
	public double? FieldStopMm { get; set; }
	public double? BarrelIn { get; set; }
}

/// <summary>Cámara del catálogo local.</summary>
public sealed class CameraCatalogEntry
{
	public string Id { get; set; } = string.Empty;
	public string Brand { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public double PixelSizeUm { get; set; }
	public int WidthPx { get; set; }
	public int HeightPx { get; set; }
	public bool IsColor { get; set; } = true;
}
