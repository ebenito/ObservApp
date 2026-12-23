namespace ObservApp.Shared.Formatters;

using System.Globalization;
using Microsoft.Extensions.Localization;
using ObservApp.Shared.Services;

/// <summary>
/// Helpers de presentación de la calculadora de tiempos de eclipse: etiquetas
/// localizadas, formateo de cuentas atrás y SVGs de fase/timeline. Todo puro y
/// estático para que las páginas y componentes solo presenten.
/// </summary>
public static class EclipseTimerUiFormatter
{
	// ── Etiquetas ─────────────────────────────────────────────────────────────

	public static string GetEventLabel(IStringLocalizer<ObservApp.Resources.Strings.App> l, EclipseEventKind kind) => kind switch
	{
		EclipseEventKind.C1               => l["Eclipse_C1"],
		EclipseEventKind.C2               => l["Eclipse_C2"],
		EclipseEventKind.C3               => l["Eclipse_C3"],
		EclipseEventKind.C4               => l["Eclipse_C4"],
		EclipseEventKind.ShadowBands      => l["Eclipse_ShadowBands"],
		EclipseEventKind.BailyBeadsStart  => l["Eclipse_BailyBeadsStart"],
		EclipseEventKind.BailyBeadsEnd    => l["Eclipse_BailyBeadsEnd"],
		EclipseEventKind.DiamondRingStart => l["Eclipse_DiamondRingStart"],
		EclipseEventKind.DiamondRingEnd   => l["Eclipse_DiamondRingEnd"],
		EclipseEventKind.Maximum          => l["Eclipse_Maximum"],
		_                                 => kind.ToString()
	};

	public static string GetAlertMessage(IStringLocalizer<ObservApp.Resources.Strings.App> l, EclipseEventKind kind) => kind switch
	{
		EclipseEventKind.C1 => l["Eclipse_Alert_C1"].Value,
		EclipseEventKind.ShadowBands => l["Eclipse_Alert_ShadowBands"].Value,
		EclipseEventKind.BailyBeadsStart => l["Eclipse_Alert_BailyStart"].Value,
		EclipseEventKind.DiamondRingStart => l["Eclipse_Alert_DiamondStart"].Value,
		EclipseEventKind.C2 => l["Eclipse_Alert_C2"].Value,
		EclipseEventKind.Maximum => l["Eclipse_Alert_Maximum"].Value,
		EclipseEventKind.C3 => l["Eclipse_Alert_C3"].Value,
		EclipseEventKind.DiamondRingEnd => l["Eclipse_Alert_DiamondEnd"].Value,
		EclipseEventKind.BailyBeadsEnd => l["Eclipse_Alert_BailyEnd"].Value,
		EclipseEventKind.C4 => l["Eclipse_Alert_C4"].Value,
		_ => string.Empty
	};

	public static string GetLocalTypeLabel(IStringLocalizer<ObservApp.Resources.Strings.App> l, LocalEclipseType t) => t switch
	{
		LocalEclipseType.Total   => l["EclipseTimer_Type_Total"],
		LocalEclipseType.Annular => l["EclipseTimer_Type_Annular"],
		_                        => l["EclipseTimer_Type_Partial"]
	};

	public static string GetLocalTypeEmoji(LocalEclipseType t) => t switch
	{
		LocalEclipseType.Total   => "🌑",
		LocalEclipseType.Annular => "💍",
		_                        => "🌒"
	};

	// ── Formateo de tiempos ───────────────────────────────────────────────────

	/// <summary>Formateador unificado de diferencias de tiempo.</summary>
	public static string FormatDiff(IStringLocalizer<ObservApp.Resources.Strings.App> l, TimeSpan diff)
	{
		if (diff.TotalSeconds <= 0)
			return l["EclipseTimer_Now"];

		if (diff.TotalDays >= 1)
		{
			int days = (int)diff.TotalDays;
			int hours = diff.Hours;
			int mins = diff.Minutes;
			int secs = diff.Seconds;
			return $"{days}{l["EclipseTimer_Days"]} {hours}{l["EclipseTimer_Hours"]} {mins:D2}{l["EclipseTimer_Minutes"]} {secs:D2}{l["EclipseTimer_Seconds"]}";
		}

		if (diff.TotalHours >= 1)
			return $"{(int)diff.TotalHours}{l["EclipseTimer_Hours"]} " +
			       $"{diff.Minutes:D2}{l["EclipseTimer_Minutes"]} " +
			       $"{diff.Seconds:D2}{l["EclipseTimer_Seconds"]}";

		return $"{diff.Minutes:D2}:{diff.Seconds:D2}";
	}

	/// <summary>Cuenta atrás para cada fila de evento, relativa a <paramref name="now"/> (real o simulado).</summary>
	public static string FormatCountdown(IStringLocalizer<ObservApp.Resources.Strings.App> l, DateTime utc, DateTime now)
	{
		var diff = utc - now;

		if (diff.TotalSeconds < -60) return l["EclipseTimer_Ago"];
		if (diff.TotalSeconds <= 0) return l["EclipseTimer_Now"];

		var prefix = l["EclipseTimer_In"].Value;
		return $"{prefix} {FormatDiff(l, diff)}";
	}

	public static string FormatTotalityDuration(TimeSpan ts)
	{
		if (ts.TotalMinutes >= 1)
			return $"{(int)ts.TotalMinutes}m {ts.Seconds:D2}s";
		return $"{ts.Seconds}s";
	}

	/// <summary>
	/// Ocultación máxima: el contacto Maximum; si no existe, la mayor CoverageFraction.
	/// </summary>
	public static double MaxCoveragePercent(LocalEclipseResult? result)
	{
		if (result == null) return 0;
		var maxContact = result.Contacts
			.FirstOrDefault(c => c.Kind == EclipseEventKind.Maximum);
		if (maxContact != null && maxContact.CoverageFraction > 0)
			return maxContact.CoverageFraction;
		// Fallback: el mayor valor disponible entre todos los contactos
		return result.Contacts.Count > 0
			? result.Contacts.Max(c => c.CoverageFraction)
			: 0;
	}

	// ── SVGs de fases ─────────────────────────────────────────────────────────

	public static string BuildPhaseSvg(
		EclipseEventKind kind,
		double coverage,
		int size,
		LocalEclipseType localType = LocalEclipseType.Partial)
	{
		var ic = CultureInfo.InvariantCulture;
		int cx = size / 2;
		int cy = size / 2;
		int r = (int)(size * 0.40);

		var sb = new System.Text.StringBuilder();
		sb.Append($"<svg width=\"{size}\" height=\"{size}\" " +
		          $"viewBox=\"0 0 {size} {size}\" " +
		          $"xmlns=\"http://www.w3.org/2000/svg\">");
		// Fondo
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{size / 2 - 1}\" fill=\"#050d1a\"/>");

		switch (kind)
		{
			// ── C1: Sol casi completo, Luna entrando por la derecha ──────────────
			case EclipseEventKind.C1:
				sb.Append(SunDisk(cx, cy, r, ic));
				int c1MoonOff = (int)(r * 1.72);
				sb.Append($"<circle cx=\"{cx + c1MoonOff}\" cy=\"{cy}\" " +
				          $"r=\"{(int)(r * 0.95)}\" fill=\"#050d1a\"/>");
				break;

			// ── C2: inicio de totalidad — disco negro puro ───────────────────────
			case EclipseEventKind.C2 when localType == LocalEclipseType.Total:
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#111\"/>");
				// Borde tenue que indica el Sol detrás
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r + 2}\" " +
				          $"fill=\"none\" stroke=\"rgba(245,158,11,0.35)\" stroke-width=\"2\"/>");
				break;

			// ── C2 anular: inicio del anillo ─────────────────────────────────────
			case EclipseEventKind.C2 when localType == LocalEclipseType.Annular:
				sb.Append(AnnularRingSvg(cx, cy, r, ic));
				break;

			// ── Maximum total: disco negro + corona ──────────────────────────────
			case EclipseEventKind.Maximum when localType == LocalEclipseType.Total:
				sb.Append(BuildCoronaSvg(cx, cy, r, size, ic));
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#080808\"/>");
				break;

			// ── Maximum anular: anillo de fuego prominente ───────────────────────
			case EclipseEventKind.Maximum when localType == LocalEclipseType.Annular:
				sb.Append(AnnularRingSvg(cx, cy, r, ic, prominent: true));
				break;

			// ── Maximum parcial: ocultación parcial ──────────────────────────────
			case EclipseEventKind.Maximum:
				sb.Append(BuildGenericPartialSvg(cx, cy, r, coverage, ic));
				break;

			// ── C3: fin de totalidad — disco negro (igual que C2) ────────────────
			case EclipseEventKind.C3 when localType == LocalEclipseType.Total:
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#111\"/>");
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r + 2}\" " +
				          $"fill=\"none\" stroke=\"rgba(245,158,11,0.35)\" stroke-width=\"2\"/>");
				break;

			case EclipseEventKind.C3 when localType == LocalEclipseType.Annular:
				sb.Append(AnnularRingSvg(cx, cy, r, ic));
				break;

			// ── C4: Sol casi completo, Luna saliendo por la izquierda ────────────
			case EclipseEventKind.C4:
				sb.Append(SunDisk(cx, cy, r, ic));
				int c4MoonOff = (int)(r * 1.72);
				sb.Append($"<circle cx=\"{cx - c4MoonOff}\" cy=\"{cy}\" " +
				          $"r=\"{(int)(r * 0.95)}\" fill=\"#050d1a\"/>");
				break;

			// ── Anillo de diamante ───────────────────────────────────────────────
			case EclipseEventKind.DiamondRingStart:
			case EclipseEventKind.DiamondRingEnd:
				sb.Append(BuildCoronaSvg(cx, cy, r, size, ic));
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#080808\"/>");
				int dpx = kind == EclipseEventKind.DiamondRingStart
					? cx - r + 3 : cx + r - 3;
				// Halo del diamante
				sb.Append($"<circle cx=\"{dpx}\" cy=\"{cy}\" r=\"{r / 4}\" " +
				          $"fill=\"rgba(255,240,180,0.25)\"/>");
				// Punto brillante
				sb.Append($"<circle cx=\"{dpx}\" cy=\"{cy}\" r=\"{r / 7}\" " +
				          $"fill=\"white\" opacity=\"0.97\"/>");
				break;

			// ── Collar de Baily ──────────────────────────────────────────────────
			case EclipseEventKind.BailyBeadsStart:
			case EclipseEventKind.BailyBeadsEnd:
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#080808\"/>");
				int beadSide = kind == EclipseEventKind.BailyBeadsStart ? -1 : 1;
				var beadRng = new Random(7);
				for (int i = -3; i <= 3; i++)
				{
					double ang = i * 0.22;
					double bx = cx + beadSide * (r - 1) * Math.Cos(ang);
					double by = cy + (r - 1) * Math.Sin(ang);
					double br = 1.8 + (3 - Math.Abs(i)) * 0.6 + beadRng.NextDouble() * 0.5;
					double op = 0.6 + (3 - Math.Abs(i)) * 0.1;
					sb.Append($"<circle cx=\"{bx.ToString("F1", ic)}\" " +
					          $"cy=\"{by.ToString("F1", ic)}\" " +
					          $"r=\"{br.ToString("F1", ic)}\" " +
					          $"fill=\"white\" opacity=\"{op.ToString("F2", ic)}\"/>");
				}
				break;

			// ── Bandas de sombra ─────────────────────────────────────────────────
			case EclipseEventKind.ShadowBands:
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" " +
				          $"fill=\"#f59e0b\" opacity=\"0.12\"/>");
				sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" " +
				          $"r=\"{(int)(r * 0.97)}\" fill=\"#080808\"/>");
				for (int b = -3; b <= 3; b++)
				{
					int by2 = cy + b * (size / 9);
					sb.Append($"<line x1=\"0\" y1=\"{by2}\" x2=\"{size}\" y2=\"{by2}\" " +
					          $"stroke=\"rgba(255,255,255,0.13)\" stroke-width=\"2\"/>");
				}
				break;

			// ── Genérico parcial ─────────────────────────────────────────────────
			default:
				sb.Append(BuildGenericPartialSvg(cx, cy, r,
					Math.Max(0.01, coverage), ic));
				break;
		}

		sb.Append("</svg>");
		return sb.ToString();
	}

	// ── Helpers SVG ───────────────────────────────────────────────────────────

	private static string SunDisk(int cx, int cy, int r, IFormatProvider ic)
		=> $"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#f59e0b\" opacity=\"0.92\"/>";

	/// <summary>Anillo de fuego para eclipses anulares.</summary>
	private static string AnnularRingSvg(int cx, int cy, int r,
		IFormatProvider ic, bool prominent = false)
	{
		var sb = new System.Text.StringBuilder();
		// Halo exterior tenue
		double halo = prominent ? 0.22 : 0.12;
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{(int)(r * 1.18)}\" " +
		          $"fill=\"rgba(245,130,20,{halo.ToString("F2", ic)})\"/>");
		// Anillo solar visible
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" fill=\"#f59e0b\" opacity=\"0.92\"/>");
		// Disco lunar negro (ligeramente menor que el Sol → anular)
		int moonR = (int)(r * (prominent ? 0.82 : 0.84));
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{moonR}\" fill=\"#050d1a\"/>");
		// Borde interior del anillo: resplandor cálido
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{moonR}\" " +
		          $"fill=\"none\" stroke=\"rgba(255,160,30,{(prominent ? "0.55" : "0.35")})\" " +
		          $"stroke-width=\"{(prominent ? 3 : 2)}\"/>");
		return sb.ToString();
	}

	private static string BuildGenericPartialSvg(
		int cx, int cy, int r, double coverage, IFormatProvider ic)
	{
		var sb = new System.Text.StringBuilder();
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{r}\" " +
		          $"fill=\"#f59e0b\" opacity=\"0.92\"/>");
		// Offset de la Luna según cobertura (0 = sin tapar, 1 = tapado total)
		double offset = r * (1.0 - coverage * 1.75);
		int moonX = (int)(cx - offset);
		sb.Append($"<circle cx=\"{moonX}\" cy=\"{cy}\" " +
		          $"r=\"{(int)(r * 0.97)}\" fill=\"#050d1a\"/>");
		return sb.ToString();
	}

	private static string BuildCoronaSvg(int cx, int cy, int r, int size, IFormatProvider ic)
	{
		var sb = new System.Text.StringBuilder();
		// Resplandor de la corona
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{(int)(r * 1.6)}\" fill=\"rgba(255,200,100,0.06)\"/>");
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{(int)(r * 1.3)}\" fill=\"rgba(255,200,100,0.10)\"/>");
		sb.Append($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{(int)(r * 1.15)}\" fill=\"rgba(255,220,120,0.18)\"/>");
		// Rayos de corona
		var rng = new Random(42);
		for (int i = 0; i < 12; i++)
		{
			double ang = i * Math.PI / 6 + rng.NextDouble() * 0.3;
			double len = r * (1.15 + rng.NextDouble() * 0.6);
			double x2  = cx + len * Math.Cos(ang);
			double y2  = cy + len * Math.Sin(ang);
			sb.Append($"<line x1=\"{cx}\" y1=\"{cy}\" x2=\"{x2.ToString("F1", ic)}\" y2=\"{y2.ToString("F1", ic)}\" stroke=\"rgba(255,220,100,0.25)\" stroke-width=\"{(1 + rng.NextDouble()).ToString("F1", ic)}\"/>");
		}
		return sb.ToString();
	}

	/// <summary>
	/// Extrae el contenido interior de un SVG generado por <see cref="BuildPhaseSvg"/>
	/// (todo excepto el tag svg exterior) para poder incrustarlo en otro SVG.
	/// </summary>
	private static string ExtractSvgInner(string svg)
	{
		int start = svg.IndexOf('>') + 1;           // fin del tag <svg ...>
		int end = svg.LastIndexOf("</svg>");       // inicio del cierre
		if (start <= 0 || end <= start) return svg;
		return svg[start..end];
	}

	// ── Timeline SVG horizontal ───────────────────────────────────────────────

	public static string BuildTimelineSvg(LocalEclipseResult? result,
		IStringLocalizer<ObservApp.Resources.Strings.App> l)
	{
		if (result == null || result.Contacts.Count < 2)
			return "<p style='color:var(--obs-comet);text-align:center'>—</p>";

		var ic = CultureInfo.InvariantCulture;
		var contacts = result.Contacts;
		int count = contacts.Count;

		int W = 560;
		int H = count > 6 ? 160 : 130;
		int lineY = H / 2;
		int iconSize = 28; // tamaño del mini-SVG de fase
		int marginX = 30;
		double step = count > 1 ? (W - marginX * 2.0) / (count - 1) : 0;

		var sb = new System.Text.StringBuilder();
		sb.Append($"<svg width=\"100%\" viewBox=\"0 0 {W} {H}\" " +
		          $"xmlns=\"http://www.w3.org/2000/svg\">");

		// ── Línea base ────────────────────────────────────────────────────────
		sb.Append($"<line x1=\"{marginX}\" y1=\"{lineY}\" x2=\"{W - marginX}\" y2=\"{lineY}\" " +
		          $"stroke=\"var(--obs-border)\" stroke-width=\"2\"/>");

		// ── Franja de totalidad / anularidad entre C2 y C3 ───────────────────
		if (result.Type is LocalEclipseType.Total or LocalEclipseType.Annular)
		{
			int idxC2 = contacts.FindIndex(c => c.Kind == EclipseEventKind.C2);
			int idxC3 = contacts.FindIndex(c => c.Kind == EclipseEventKind.C3);
			if (idxC2 >= 0 && idxC3 >= 0)
			{
				double x2 = marginX + idxC2 * step;
				double x3 = marginX + idxC3 * step;
				string fc = result.Type == LocalEclipseType.Total
					? "rgba(46,196,182,0.18)" : "rgba(244,196,48,0.15)";
				sb.Append($"<rect x=\"{x2.ToString("F0", ic)}\" y=\"{lineY - 12}\" " +
				          $"width=\"{(x3 - x2).ToString("F0", ic)}\" height=\"24\" " +
				          $"fill=\"{fc}\" rx=\"3\"/>");
			}
		}

		// ── Eventos distribuidos uniformemente ────────────────────────────────
		for (int i = 0; i < count; i++)
		{
			var c = contacts[i];
			double x = marginX + i * step;
			string xStr = x.ToString("F0", ic);

			bool isKey = c.Kind is EclipseEventKind.C1 or EclipseEventKind.C2
			                    or EclipseEventKind.Maximum
			                    or EclipseEventKind.C3 or EclipseEventKind.C4;

			bool labelAbove = (i % 2 == 0);
			int textY = labelAbove ? lineY - 26 : lineY + 32;
			int timeY = labelAbove ? lineY - 15 : lineY + 21;
			int tickY1 = labelAbove ? lineY - 7 : lineY + 7;
			int tickY2 = labelAbove ? lineY - 11 : lineY + 11;

			string dotColor = isKey ? "var(--obs-star)" : "var(--obs-comet)";
			string textColor = isKey ? "var(--obs-star)" : "var(--obs-comet)";

			if (isKey)
			{
				// ── Icono de fase incrustado ──────────────────────────────────
				// Extraemos el interior del SVG generado por BuildPhaseSvg y lo
				// posicionamos centrado sobre la línea con un <g transform>
				string phaseSvg = BuildPhaseSvg(c.Kind, c.CoverageFraction,
				                                iconSize, result.Type);
				string phaseInner = ExtractSvgInner(phaseSvg);
				double gx = x - iconSize / 2.0;
				double gy = lineY - iconSize / 2.0;
				sb.Append($"<g transform=\"translate({gx.ToString("F1", ic)},{gy.ToString("F1", ic)})\">");
				sb.Append(phaseInner);
				sb.Append("</g>");
			}
			else
			{
				// Punto pequeño para eventos secundarios
				sb.Append($"<circle cx=\"{xStr}\" cy=\"{lineY}\" r=\"3\" " +
				          $"fill=\"{dotColor}\" opacity=\"0.6\"/>");
			}

			// Tick vertical
			sb.Append($"<line x1=\"{xStr}\" y1=\"{tickY1}\" " +
			          $"x2=\"{xStr}\" y2=\"{tickY2}\" " +
			          $"stroke=\"{dotColor}\" stroke-width=\"1\" opacity=\"0.5\"/>");

			// Hora
			string timeStr = c.UtcTime.ToLocalTime().ToString("HH:mm:ss");
			sb.Append($"<text x=\"{xStr}\" y=\"{timeY}\" " +
			          $"text-anchor=\"middle\" fill=\"{textColor}\" " +
			          $"font-size=\"7\">{timeStr}</text>");

			// Etiqueta nombre
			string label = GetEventLabel(l, c.Kind);

			sb.Append($"<text x=\"{xStr}\" y=\"{textY}\" " +
			          $"text-anchor=\"middle\" fill=\"{textColor}\" " +
			          $"font-size=\"{(isKey ? 8 : 7)}\" " +
			          $"{(isKey ? "font-weight=\"700\"" : "")}>{label}</text>");
		}

		sb.Append("</svg>");
		return sb.ToString();
	}
}
