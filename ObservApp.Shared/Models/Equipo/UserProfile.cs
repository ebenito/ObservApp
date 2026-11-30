namespace ObservApp.Shared.Models;

using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

/// <summary>
/// Perfil del usuario en la tabla <c>profiles</c>: nick visible en la app y avatar elegido
/// de la galería predefinida (<see cref="AvatarCatalog"/>).
/// </summary>
[Table("profiles")]
public class UserProfile : BaseModel
{
	[PrimaryKey("user_id", true)]
	public string UserId { get; set; } = string.Empty;

	[Column("email")]
	public string Email { get; set; } = string.Empty;

	[Column("nick")]
	public string Nick { get; set; } = string.Empty;

	/// <summary>Identificador estable del avatar (<see cref="AvatarCatalog"/>).</summary>
	[Column("avatar_id")]
	public string AvatarId { get; set; } = AvatarCatalog.DefaultId;

	[Column("created_at")]
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	[Column("updated_at")]
	public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
