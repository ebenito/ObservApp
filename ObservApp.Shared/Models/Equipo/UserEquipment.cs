namespace ObservApp.Shared.Models;

using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

/// <summary>Telescopio del usuario (tabla <c>user_telescopes</c>).</summary>
/// <remarks>
/// Los datos ópticos se copian aunque el equipo venga del catálogo local: <see cref="CatalogId"/>
/// es solo la referencia y <see cref="IsManual"/> indica que el usuario lo introdujo a mano.
/// </remarks>
[Table("user_telescopes")]
public class UserTelescope : BaseModel
{
	[PrimaryKey("id", true)]
	public Guid Id { get; set; } = Guid.NewGuid();

	[Column("user_id")]
	public string UserId { get; set; } = string.Empty;

	[Column("catalog_id")]
	public string? CatalogId { get; set; }

	[Column("brand")]
	public string Brand { get; set; } = string.Empty;

	[Column("name")]
	public string Name { get; set; } = string.Empty;

	/// <summary>Tipo óptico; valores en <see cref="TelescopeOpticalTypes"/>.</summary>
	[Column("optical_type")]
	public string OpticalType { get; set; } = string.Empty;

	[Column("aperture_mm")]
	public double ApertureMm { get; set; }

	[Column("focal_mm")]
	public double FocalMm { get; set; }

	[Column("is_manual")]
	public bool IsManual { get; set; }

	/// <summary>Telescopio principal: el que se muestra en la portada y precargan las calculadoras.</summary>
	[Column("is_default")]
	public bool IsDefault { get; set; }

	[Column("created_at")]
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	// Métodos y no propiedades para que el serializador de Supabase no los mande como columnas.

	/// <summary>Relación focal (f/N).</summary>
	public double GetFocalRatio() => ApertureMm > 0 ? FocalMm / ApertureMm : 0;

	/// <summary>Nombre para mostrar: marca + modelo.</summary>
	public string GetDisplayName() => EquipmentText.DisplayName(Brand, Name);

	/// <summary>Copia para editar en un formulario sin tocar la caché del servicio.</summary>
	public UserTelescope Clone() => (UserTelescope)MemberwiseClone();
}

/// <summary>Ocular del usuario (tabla <c>user_eyepieces</c>).</summary>
[Table("user_eyepieces")]
public class UserEyepiece : BaseModel
{
	[PrimaryKey("id", true)]
	public Guid Id { get; set; } = Guid.NewGuid();

	[Column("user_id")]
	public string UserId { get; set; } = string.Empty;

	[Column("catalog_id")]
	public string? CatalogId { get; set; }

	[Column("brand")]
	public string Brand { get; set; } = string.Empty;

	[Column("name")]
	public string Name { get; set; } = string.Empty;

	[Column("focal_mm")]
	public double FocalMm { get; set; }

	/// <summary>Campo aparente en grados.</summary>
	[Column("afov_deg")]
	public double AfovDeg { get; set; }

	/// <summary>Diafragma de campo en mm (opcional; da un campo real más preciso).</summary>
	[Column("field_stop_mm")]
	public double? FieldStopMm { get; set; }

	/// <summary>Diámetro del barril en pulgadas (1,25 o 2); nulo si no se conoce.</summary>
	[Column("barrel_in")]
	public double? BarrelIn { get; set; }

	[Column("is_manual")]
	public bool IsManual { get; set; }

	[Column("created_at")]
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public string GetDisplayName() => EquipmentText.DisplayName(Brand, Name);

	public UserEyepiece Clone() => (UserEyepiece)MemberwiseClone();
}

/// <summary>Cámara del usuario (tabla <c>user_cameras</c>).</summary>
[Table("user_cameras")]
public class UserCamera : BaseModel
{
	[PrimaryKey("id", true)]
	public Guid Id { get; set; } = Guid.NewGuid();

	[Column("user_id")]
	public string UserId { get; set; } = string.Empty;

	[Column("catalog_id")]
	public string? CatalogId { get; set; }

	[Column("brand")]
	public string Brand { get; set; } = string.Empty;

	[Column("name")]
	public string Name { get; set; } = string.Empty;

	[Column("pixel_size_um")]
	public double PixelSizeUm { get; set; }

	[Column("width_px")]
	public int WidthPx { get; set; }

	[Column("height_px")]
	public int HeightPx { get; set; }

	[Column("is_color")]
	public bool IsColor { get; set; } = true;

	[Column("is_manual")]
	public bool IsManual { get; set; }

	[Column("created_at")]
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public double GetSensorWidthMm() => WidthPx * PixelSizeUm / 1000d;

	public double GetSensorHeightMm() => HeightPx * PixelSizeUm / 1000d;

	public string GetDisplayName() => EquipmentText.DisplayName(Brand, Name);

	public UserCamera Clone() => (UserCamera)MemberwiseClone();
}

/// <summary>Enlace n:m entre telescopio y ocular (tabla <c>user_telescope_eyepieces</c>).</summary>
[Table("user_telescope_eyepieces")]
public class UserTelescopeEyepiece : BaseModel
{
	[PrimaryKey("telescope_id", true)]
	public Guid TelescopeId { get; set; }

	[PrimaryKey("eyepiece_id", true)]
	public Guid EyepieceId { get; set; }

	[Column("user_id")]
	public string UserId { get; set; } = string.Empty;
}

/// <summary>Valores de <see cref="UserTelescope.OpticalType"/> y del catálogo.</summary>
public static class TelescopeOpticalTypes
{
	public const string Newtonian = "newtonian";
	public const string Dobsonian = "dobsonian";
	public const string RefractorApo = "refractor-apo";
	public const string RefractorAchromat = "refractor-achromat";
	public const string SchmidtCassegrain = "sct";
	public const string Maksutov = "maksutov";
	public const string RitcheyChretien = "rc";
	public const string Astrograph = "astrograph";
	public const string Smart = "smart";

	public static readonly IReadOnlyList<string> All =
	[
		Newtonian, Dobsonian, RefractorApo, RefractorAchromat, SchmidtCassegrain,
		Maksutov, RitcheyChretien, Astrograph, Smart
	];
}

internal static class EquipmentText
{
	public static string DisplayName(string brand, string name)
	{
		brand = brand?.Trim() ?? string.Empty;
		name = name?.Trim() ?? string.Empty;

		if (brand.Length == 0)
		{
			return name;
		}

		return name.StartsWith(brand, StringComparison.OrdinalIgnoreCase) ? name : $"{brand} {name}";
	}
}
