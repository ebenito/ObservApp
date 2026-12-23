namespace ObservApp.Shared.Services;

public interface IResolutionCalculatorService
{
	ResolutionCalculationResult Calculate(ResolutionCalculationInput input);
}

public readonly record struct ResolutionCalculationInput(double ApertureMm, double WavelengthNm);

public readonly record struct ResolutionCalculationResult(double DawesLimitArcsec, double RayleighLimitArcsec, double TheoreticalResolutionMicrorad);
