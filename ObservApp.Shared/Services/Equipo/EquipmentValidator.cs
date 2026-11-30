namespace ObservApp.Shared.Services;

using System.Text.RegularExpressions;
using ObservApp.Shared.Models;

/// <summary>
/// Validaciones del perfil y del equipo. Devuelven la clave de recurso del error
/// (<c>Profile_Error_*</c>, <c>Equipment_Error_*</c>) o <c>null</c> si es válido.
/// </summary>
public static partial class EquipmentValidator
{
	public const int NickMinLength = 3;
	public const int NickMaxLength = 24;

	[GeneratedRegex(@"^[\p{L}\p{Nd}_.\-]+$")]
	private static partial Regex NickPattern();

	public static string NormalizeNick(string? nick) => (nick ?? string.Empty).Trim();

	public static string? ValidateNick(string? nick)
	{
		var value = NormalizeNick(nick);
		if (value.Length < NickMinLength || value.Length > NickMaxLength)
		{
			return "Profile_Error_NickLength";
		}

		return NickPattern().IsMatch(value) ? null : "Profile_Error_NickInvalid";
	}

	/// <summary>Propone un nick a partir del nombre visible o de la parte local del email.</summary>
	public static string SuggestNick(string? displayName, string? email)
	{
		var source = !string.IsNullOrWhiteSpace(displayName) && !displayName.Contains('@')
			? displayName
			: (email ?? string.Empty).Split('@')[0];

		var cleaned = new string(source.Trim().Select(c => char.IsLetterOrDigit(c) || c is '_' or '.' or '-' ? c : '_').ToArray());
		if (cleaned.Length > NickMaxLength)
		{
			cleaned = cleaned[..NickMaxLength];
		}

		return cleaned.Length >= NickMinLength ? cleaned : cleaned.PadRight(NickMinLength, '_');
	}

	public static string? Validate(UserTelescope telescope)
	{
		if (string.IsNullOrWhiteSpace(telescope.Name))
		{
			return "Equipment_Error_NameRequired";
		}

		return IsPositive(telescope.ApertureMm) && IsPositive(telescope.FocalMm) ? null : "Equipment_Error_Positive";
	}

	public static string? Validate(UserEyepiece eyepiece)
	{
		if (string.IsNullOrWhiteSpace(eyepiece.Name))
		{
			return "Equipment_Error_NameRequired";
		}

		if (!IsPositive(eyepiece.FocalMm) || !IsPositive(eyepiece.AfovDeg) || eyepiece.AfovDeg > 120)
		{
			return "Equipment_Error_Positive";
		}

		return eyepiece.FieldStopMm is null || IsPositive(eyepiece.FieldStopMm.Value) ? null : "Equipment_Error_Positive";
	}

	public static string? Validate(UserCamera camera)
	{
		if (string.IsNullOrWhiteSpace(camera.Name))
		{
			return "Equipment_Error_NameRequired";
		}

		return IsPositive(camera.PixelSizeUm) && camera.WidthPx > 0 && camera.HeightPx > 0 ? null : "Equipment_Error_Positive";
	}

	private static bool IsPositive(double value) => double.IsFinite(value) && value > 0;
}
