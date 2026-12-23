namespace ObservApp.Shared.Services;

public sealed class PlateScaleCalculatorService : IPlateScaleCalculatorService
{
	private const double ArcsecFactor = 206.265d;

	public PlateScaleCalculationResult Calculate(PlateScaleCalculationInput input)
	{
		if (input.TelescopeFocalLengthMm <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(input.TelescopeFocalLengthMm), "Telescope focal length must be greater than zero.");
		}

		if (input.PixelSizeMicrons <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(input.PixelSizeMicrons), "Pixel size must be greater than zero.");
		}

		if (input.SensorWidthPixels <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(input.SensorWidthPixels), "Sensor width in pixels must be greater than zero.");
		}

		if (input.SensorHeightPixels <= 0)
		{
			throw new ArgumentOutOfRangeException(nameof(input.SensorHeightPixels), "Sensor height in pixels must be greater than zero.");
		}

		var arcsecPerPixel = ArcsecFactor * input.PixelSizeMicrons / input.TelescopeFocalLengthMm;
		var fieldWidthArcmin = (arcsecPerPixel * input.SensorWidthPixels) / 60d;
		var fieldHeightArcmin = (arcsecPerPixel * input.SensorHeightPixels) / 60d;

		return new PlateScaleCalculationResult(arcsecPerPixel, fieldWidthArcmin, fieldHeightArcmin);
	}
}
