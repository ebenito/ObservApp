namespace ObservApp.Shared.Services;

using ObservApp.Shared.Models;

/// <summary>Combinación telescopio + ocular para el resumen de la portada.</summary>
public sealed record EyepieceCombination(
	UserEyepiece Eyepiece,
	double Magnification,
	double ExitPupilMm,
	double TrueFieldDeg);

/// <summary>Cálculos ópticos básicos sobre el equipo del usuario.</summary>
public static class EquipmentOptics
{
	public static EyepieceCombination Combine(UserTelescope telescope, UserEyepiece eyepiece)
	{
		var magnification = eyepiece.FocalMm > 0 ? telescope.FocalMm / eyepiece.FocalMm : 0;
		var exitPupil = magnification > 0 ? telescope.ApertureMm / magnification : 0;

		// Con diafragma de campo el resultado es exacto; si no, aproximación AFOV / aumentos.
		var trueField = eyepiece.FieldStopMm is > 0 && telescope.FocalMm > 0
			? eyepiece.FieldStopMm.Value / telescope.FocalMm * (180d / Math.PI)
			: magnification > 0 ? eyepiece.AfovDeg / magnification : 0;

		return new EyepieceCombination(eyepiece, magnification, exitPupil, trueField);
	}

	public static IReadOnlyList<EyepieceCombination> CombineAll(UserTelescope telescope, IEnumerable<UserEyepiece> eyepieces) =>
		eyepieces
			.Select(e => Combine(telescope, e))
			.OrderBy(c => c.Magnification)
			.ToList();
}
