namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

/// <summary>
/// Catálogo local de telescopios, oculares y cámaras (<c>Resources/equipment-catalog.json</c>).
/// Permite añadir equipo sin teclear sus datos ópticos.
/// </summary>
public interface IEquipmentCatalogProvider
{
	EquipmentCatalog Catalog { get; }

	IReadOnlyList<TelescopeCatalogEntry> SearchTelescopes(string? query, int max = 20);

	IReadOnlyList<EyepieceCatalogEntry> SearchEyepieces(string? query, int max = 20);

	IReadOnlyList<CameraCatalogEntry> SearchCameras(string? query, int max = 20);
}
