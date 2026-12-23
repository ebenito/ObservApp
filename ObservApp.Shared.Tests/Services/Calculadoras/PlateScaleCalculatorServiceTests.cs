using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Calculadoras;

public sealed class PlateScaleCalculatorServiceTests
{
	[Fact]
	public void Calculate_WithValidInput_ReturnsExpectedValues()
	{
		var service = new PlateScaleCalculatorService();

		var result = service.Calculate(new PlateScaleCalculationInput(900, 3.75, 3000, 2000));

		Assert.Equal(0.859, result.ArcsecPerPixel, 3);
		Assert.Equal(42.97, result.FieldWidthArcmin, 2);
		Assert.Equal(28.65, result.FieldHeightArcmin, 2);
	}

	[Theory]
	[InlineData(0, 3.75, 3000, 2000)]
	[InlineData(900, 0, 3000, 2000)]
	[InlineData(900, 3.75, 0, 2000)]
	[InlineData(900, 3.75, 3000, 0)]
	public void Calculate_WithInvalidInput_Throws(double focal, double pixel, int w, int h)
	{
		var service = new PlateScaleCalculatorService();

		Assert.Throws<ArgumentOutOfRangeException>(() => service.Calculate(new PlateScaleCalculationInput(focal, pixel, w, h)));
	}
}
