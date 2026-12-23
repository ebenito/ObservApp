using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Calculadoras;

public sealed class ResolutionCalculatorServiceTests
{
	[Fact]
	public void Calculate_WithValidInput_ReturnsExpectedValues()
	{
		var service = new ResolutionCalculatorService();

		var result = service.Calculate(new ResolutionCalculationInput(130, 550));

		Assert.Equal(0.8923, result.DawesLimitArcsec, 3);
		Assert.Equal(1.0615, result.RayleighLimitArcsec, 3);
		Assert.True(result.TheoreticalResolutionMicrorad > 0);
	}

	[Theory]
	[InlineData(0, 550)]
	[InlineData(130, 0)]
	public void Calculate_WithInvalidInput_Throws(double aperture, double wavelength)
	{
		var service = new ResolutionCalculatorService();

		Assert.Throws<ArgumentOutOfRangeException>(() => service.Calculate(new ResolutionCalculationInput(aperture, wavelength)));
	}
}
