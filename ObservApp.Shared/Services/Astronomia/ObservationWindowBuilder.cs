namespace ObservApp.Shared.Services;

public readonly record struct ObservationWindow(DateTime StartUtc, DateTime EndUtc)
{
	public TimeSpan Duration => EndUtc - StartUtc;
}

/// <summary>
/// Construye ventanas temporales de observación a partir de una hora local elegida por el usuario.
/// Se usa como base para filtrar objetos visibles en el intervalo de sesión.
/// </summary>
public static class ObservationWindowBuilder
{
	public static ObservationWindow BuildFromLocalStart(DateTime localStart, int durationHours = 3)
	{
		if (durationHours < 1 || durationHours > 12)
		{
			throw new ArgumentOutOfRangeException(nameof(durationHours), "La duración debe estar entre 1 y 12 horas.");
		}

		var startLocal = localStart.Kind switch
		{
			DateTimeKind.Local => localStart,
			DateTimeKind.Utc => localStart.ToLocalTime(),
			_ => DateTime.SpecifyKind(localStart, DateTimeKind.Local)
		};

		var endLocal = startLocal.AddHours(durationHours);
		return new ObservationWindow(startLocal.ToUniversalTime(), endLocal.ToUniversalTime());
	}
}
