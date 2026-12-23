using ObservApp.Shared.Models;
using Xunit;

namespace ObservApp.Shared.Tests.Services.Equipo;

public sealed class AvatarCatalogTests
{
	[Fact]
	public void Ids_AreUniqueAndIncludeDefault()
	{
		var ids = AvatarCatalog.All.Select(a => a.Id).ToList();

		Assert.Equal(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count());
		Assert.Contains(AvatarCatalog.DefaultId, ids);
	}

	[Fact]
	public void Get_UnknownId_ReturnsDefault()
	{
		Assert.Equal(AvatarCatalog.DefaultId, AvatarCatalog.Get("no-existe").Id);
		Assert.Equal(AvatarCatalog.DefaultId, AvatarCatalog.Get(null).Id);
		Assert.Equal("moon", AvatarCatalog.Get("MOON").Id);
	}

	[Fact]
	public void GetImagePath_PointsToStaticAssets()
	{
		Assert.Equal("_content/ObservApp.Shared/avatars/galaxy.svg", AvatarCatalog.GetImagePath("galaxy"));
	}

	[Fact]
	public void EveryAvatar_HasASmallImageFile()
	{
		var folder = FindAvatarsFolder();

		Assert.All(AvatarCatalog.All, avatar =>
		{
			var file = new FileInfo(Path.Combine(folder, avatar.FileName));
			Assert.True(file.Exists, $"Falta {file.FullName}");
			Assert.InRange(file.Length, 1, 8 * 1024);
		});
	}

	private static string FindAvatarsFolder()
	{
		for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
		{
			var candidate = Path.Combine(dir.FullName, "ObservApp.Shared", "wwwroot", "avatars");
			if (Directory.Exists(candidate))
			{
				return candidate;
			}
		}

		throw new DirectoryNotFoundException("No se encontró ObservApp.Shared/wwwroot/avatars");
	}
}
