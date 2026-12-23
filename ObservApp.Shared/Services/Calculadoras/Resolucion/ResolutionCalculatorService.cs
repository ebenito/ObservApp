namespace ObservApp.Shared.Services;

public sealed class ResolutionCalculatorService : IResolutionCalculatorService
{
	public ResolutionCalculationResult Calculate(ResolutionCalculationInput input)
	{
		if (input.ApertureMm <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(input.ApertureMm), "Aperture must be greater than zero.");
		}

		if (input.WavelengthNm <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(input.WavelengthNm), "Wavelength must be greater than zero.");
		}

		var dawes = 116d / input.ApertureMm;
		var rayleigh = 138d / input.ApertureMm;

		var apertureMeters = input.ApertureMm / 1000d;
		var wavelengthMeters = input.WavelengthNm * 1e-9;
		var thetaRad = 1.22d * wavelengthMeters / apertureMeters;
		var thetaMicroRad = thetaRad * 1_000_000d;

		return new ResolutionCalculationResult(dawes, rayleigh, thetaMicroRad);
	}
}
