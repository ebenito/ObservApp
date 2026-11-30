namespace ObservApp.Shared.Services;

public interface IPlateScaleCalculatorService
{
	PlateScaleCalculationResult Calculate(PlateScaleCalculationInput input);
}

public readonly record struct PlateScaleCalculationInput(double TelescopeFocalLengthMm, double PixelSizeMicrons, int SensorWidthPixels, int SensorHeightPixels);

public readonly record struct PlateScaleCalculationResult(double ArcsecPerPixel, double FieldWidthArcmin, double FieldHeightArcmin);
