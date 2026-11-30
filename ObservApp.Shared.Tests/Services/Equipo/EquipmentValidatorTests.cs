using ObservApp.Shared.Models;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Equipo;

public sealed class EquipmentValidatorTests
{
	[Theory]
	[InlineData("Esteban")]
	[InlineData("astro_fan.42")]
	[InlineData("Ñandú-Óptico")]
	[InlineData("  abc  ")]
	public void ValidateNick_AcceptsValidNicks(string nick)
	{
		Assert.Null(EquipmentValidator.ValidateNick(nick));
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("ab")]
	[InlineData("abcdefghijklmnopqrstuvwxy")]
	public void ValidateNick_RejectsWrongLength(string? nick)
	{
		Assert.Equal("Profile_Error_NickLength", EquipmentValidator.ValidateNick(nick));
	}

	[Theory]
	[InlineData("con espacio")]
	[InlineData("mal@nick")]
	[InlineData("<script>")]
	public void ValidateNick_RejectsInvalidCharacters(string nick)
	{
		Assert.Equal("Profile_Error_NickInvalid", EquipmentValidator.ValidateNick(nick));
	}

	[Fact]
	public void SuggestNick_UsesDisplayNameWhenItIsNotAnEmail()
	{
		Assert.Equal("Juan_Perez", EquipmentValidator.SuggestNick("Juan Perez", "jp@example.com"));
	}

	[Fact]
	public void SuggestNick_FallsBackToEmailLocalPart()
	{
		Assert.Equal("jp.astro", EquipmentValidator.SuggestNick("jp.astro@example.com", "jp.astro@example.com"));
		Assert.Equal("observer", EquipmentValidator.SuggestNick(null, "observer@example.com"));
	}

	[Fact]
	public void SuggestNick_AlwaysProducesAValidNick()
	{
		Assert.Null(EquipmentValidator.ValidateNick(EquipmentValidator.SuggestNick(null, "a@b.c")));
		Assert.Null(EquipmentValidator.ValidateNick(EquipmentValidator.SuggestNick(new string('x', 40), null)));
	}

	[Fact]
	public void ValidateTelescope_RequiresNameAndPositiveOptics()
	{
		Assert.Equal("Equipment_Error_NameRequired", EquipmentValidator.Validate(new UserTelescope { ApertureMm = 200, FocalMm = 1200 }));
		Assert.Equal("Equipment_Error_Positive", EquipmentValidator.Validate(new UserTelescope { Name = "X", ApertureMm = 0, FocalMm = 1200 }));
		Assert.Equal("Equipment_Error_Positive", EquipmentValidator.Validate(new UserTelescope { Name = "X", ApertureMm = 200, FocalMm = double.NaN }));
		Assert.Null(EquipmentValidator.Validate(new UserTelescope { Name = "X", ApertureMm = 200, FocalMm = 1200 }));
	}

	[Fact]
	public void ValidateEyepiece_ChecksAfovRangeAndOptionalFieldStop()
	{
		Assert.Null(EquipmentValidator.Validate(new UserEyepiece { Name = "X", FocalMm = 25, AfovDeg = 52 }));
		Assert.Null(EquipmentValidator.Validate(new UserEyepiece { Name = "X", FocalMm = 25, AfovDeg = 52, FieldStopMm = 21.5 }));
		Assert.Equal("Equipment_Error_Positive", EquipmentValidator.Validate(new UserEyepiece { Name = "X", FocalMm = 25, AfovDeg = 130 }));
		Assert.Equal("Equipment_Error_Positive", EquipmentValidator.Validate(new UserEyepiece { Name = "X", FocalMm = 25, AfovDeg = 52, FieldStopMm = -1 }));
	}

	[Fact]
	public void ValidateCamera_RequiresPositiveSensor()
	{
		Assert.Null(EquipmentValidator.Validate(new UserCamera { Name = "X", PixelSizeUm = 3.76, WidthPx = 6248, HeightPx = 4176 }));
		Assert.Equal("Equipment_Error_Positive", EquipmentValidator.Validate(new UserCamera { Name = "X", PixelSizeUm = 3.76, WidthPx = 0, HeightPx = 4176 }));
	}
}
