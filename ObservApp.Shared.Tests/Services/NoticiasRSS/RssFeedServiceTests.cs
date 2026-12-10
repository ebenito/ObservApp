using System.Net;
using System.Text;
using Microsoft.Extensions.Localization;
using ObservApp.Shared.Services;
using Xunit;

namespace ObservApp.Shared.Tests.Services.NoticiasRSS;

public sealed class RssFeedServiceTests
{
	private const string RssXml =
		"""
		<?xml version="1.0" encoding="UTF-8"?>
		<rss version="2.0" xmlns:content="http://purl.org/rss/1.0/modules/content/" xmlns:media="http://search.yahoo.com/mrss/">
		<channel><title>Cosmos Blog</title><language>es-ES</language>
		<item><title>Lluvia de Perseidas</title><link>https://example.com/1/</link>
		  <pubDate>Sun, 01 Nov 2026 10:00:00 +0000</pubDate>
		  <description>&lt;p&gt;Máximo de la lluvia&lt;/p&gt;</description>
		  <content:encoded>&lt;p&gt;Artículo completo&lt;/p&gt;&lt;img src="https://example.com/foto.jpg"&gt;</content:encoded>
		  <enclosure url="https://example.com/enclosure.jpg" type="image/jpeg" /></item>
		<item><title>Sin fecha</title><link>https://example.com/2/</link>
		  <description>otra noticia</description></item>
		</channel></rss>
		""";

	private const string AtomXml =
		"""
		<?xml version="1.0" encoding="UTF-8"?>
		<feed xmlns="http://www.w3.org/2005/Atom">
		<title>Astro Feed</title>
		<entry><title>Eclipse total</title>
		  <link rel="alternate" href="https://example.com/atom/1/" />
		  <link rel="self" href="https://example.com/atom/1/self" />
		  <published>2026-11-02T08:30:00Z</published>
		  <summary>Resumen del eclipse</summary>
		  <content>&lt;p&gt;Contenido Atom&lt;/p&gt;</content></entry>
		</feed>
		""";

	// ── Parseo RSS 2.0 ────────────────────────────────────────────────────────

	[Fact]
	public async Task GetItemsFromSourceAsync_RssFeed_ParsesItemsSortedAndComplete()
	{
		var source = new RssSource("cosmos", "Cosmos Blog", "https://example.com/feed", IsBuiltIn: true);
		var service = Create(new FakeHandler(_ => Xml(RssXml)));

		var items = await service.GetItemsFromSourceAsync(source, TestContext.Current.CancellationToken);

		Assert.Equal(2, items.Count);
		// Ordenado por fecha descendente: el ítem con pubDate primero.
		var first = items[0];
		Assert.Equal("Lluvia de Perseidas", first.Title);
		Assert.Equal("https://example.com/1/", first.Link);
		Assert.Equal("Cosmos Blog", first.SourceName);
		// El código de idioma se normaliza a dos letras ("es-ES" → "es").
		Assert.Equal("es", first.LanguageCode);
		// content:encoded gana a description como contenido completo.
		Assert.Contains("Artículo completo", first.ContentHtml);
		Assert.Equal("Máximo de la lluvia", first.Summary);
		// enclosure gana a la <img> del contenido como imagen destacada.
		Assert.Equal("https://example.com/enclosure.jpg", first.ImageUrl);
		Assert.Equal(new DateTime(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc), first.PublishedUtc);

		// Ítem sin pubDate: fecha mínima y sin imagen.
		var second = items[1];
		Assert.Equal("Sin fecha", second.Title);
		Assert.Equal(DateTime.MinValue, second.PublishedUtc);
		Assert.Null(second.ImageUrl);
		Assert.Null(service.GetLastError("cosmos"));
	}

	[Fact]
	public async Task GetItemsFromSourceAsync_AtomFeed_ExtractsAlternateLinkPublishedAndLang()
	{
		var source = new RssSource("atom", "Astro Feed", "https://example.com/atom", IsBuiltIn: true);
		var service = Create(new FakeHandler(_ => Xml(AtomXml)));

		var items = await service.GetItemsFromSourceAsync(source, TestContext.Current.CancellationToken);

		var item = Assert.Single(items);
		Assert.Equal("Eclipse total", item.Title);
		// El enlace alternate, no el self.
		Assert.Equal("https://example.com/atom/1/", item.Link);
		Assert.Equal(new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc), item.PublishedUtc);
		// Feed sin xml:lang: código por defecto "es".
		Assert.Equal("es", item.LanguageCode);
		Assert.Contains("Contenido Atom", item.ContentHtml);
	}

	[Fact]
	public async Task GetItemsAsync_MergesSourcesByDateDescending()
	{
		var sources = new[]
		{
			new RssSource("a", "A", "https://example.com/a", IsBuiltIn: true),
			new RssSource("b", "B", "https://example.com/b", IsBuiltIn: true),
		};
		var handler = new FakeHandler(req => Xml(
			req.RequestUri!.Host == "example.com" && req.RequestUri!.AbsolutePath == "/a" ? RssXml : AtomXml));
		var service = Create(handler);

		var items = await service.GetItemsAsync(sources, TestContext.Current.CancellationToken);

		Assert.Equal(3, items.Count);
		Assert.True(items[0].PublishedUtc >= items[1].PublishedUtc);
		Assert.True(items[1].PublishedUtc >= items[2].PublishedUtc);
		Assert.Equal(2, handler.Requests.Count);
	}

	// ── Validación de contenido (IsValidXml vía la API pública) ──────────────

	[Fact]
	public async Task GetItemsFromSourceAsync_HtmlInsteadOfXml_RetriesAndReturnsEmptyWithError()
	{
		var source = new RssSource("html", "Html Site", "https://example.com/feed", IsBuiltIn: true);
		var handler = new FakeHandler(_ => Xml(
			"<!DOCTYPE html><html><body><p>Página de error</p></body></html>"));
		var service = Create(handler);

		var items = await service.GetItemsFromSourceAsync(source, TestContext.Current.CancellationToken);

		Assert.Empty(items);
		// Reintentos (3 peticiones) antes de rendirse, y error registrado por Id de fuente.
		Assert.Equal(3, handler.Requests.Count);
		Assert.NotNull(service.GetLastError("html"));
	}

	[Fact]
	public async Task GetItemsFromSourceAsync_HtmlThenXml_RecoversOnRetry()
	{
		var source = new RssSource("flaky", "Flaky Site", "https://example.com/feed", IsBuiltIn: true);
		var calls = 0;
		var handler = new FakeHandler(_ =>
		{
			calls++;
			return calls == 1
				? Xml("<html><body>maintenance</body></html>")
				: Xml(RssXml);
		});
		var service = Create(handler);

		var items = await service.GetItemsFromSourceAsync(source, TestContext.Current.CancellationToken);

		Assert.Equal(2, items.Count);
		Assert.Equal(2, handler.Requests.Count);
		Assert.Null(service.GetLastError("flaky"));
	}

	[Fact]
	public async Task GetItemsFromSourceAsync_MalformedXml_ReturnsEmptyWithError()
	{
		var source = new RssSource("broken", "Broken Feed", "https://example.com/feed", IsBuiltIn: true);
		var service = Create(new FakeHandler(_ => Xml(
			"""
			<?xml version="1.0"?>
			<rss version="2.0"><channel><title>Sin cerrar
			""")));

		var items = await service.GetItemsFromSourceAsync(source, TestContext.Current.CancellationToken);

		Assert.Empty(items);
		Assert.NotNull(service.GetLastError("broken"));
	}

	[Fact]
	public async Task GetItemsFromSourceAsync_EmptyResponse_ReturnsEmptyWithError()
	{
		var source = new RssSource("empty", "Empty Feed", "https://example.com/feed", IsBuiltIn: true);
		var service = Create(new FakeHandler(_ => Xml("   ")));

		var items = await service.GetItemsFromSourceAsync(source, TestContext.Current.CancellationToken);

		Assert.Empty(items);
		Assert.NotNull(service.GetLastError("empty"));
	}

	[Fact]
	public async Task GetItemsFromSourceAsync_CanceledToken_ReturnsEmptyWithoutThrowing()
	{
		var source = new RssSource("cancel", "Canceled", "https://example.com/feed", IsBuiltIn: true);
		var service = Create(new FakeHandler(_ => Xml(RssXml)));

		var items = await service.GetItemsFromSourceAsync(source, new CancellationToken(canceled: true));

		Assert.Empty(items);
		Assert.NotNull(service.GetLastError("cancel"));
	}

	// ── Resumen y limpieza de texto ───────────────────────────────────────────

	[Fact]
	public async Task GetItemsFromSourceAsync_LongDescription_TruncatesSummaryAtWordBoundary()
	{
		var longText = string.Concat(Enumerable.Repeat("palabra ", 60)); // 480 caracteres
		var xml =
			$"""
			<?xml version="1.0"?>
			<rss version="2.0"><channel><title>T</title>
			<item><title>Largo</title><link>https://example.com/1/</link>
			<description>{longText}final</description></item>
			</channel></rss>
			""";
		var service = Create(new FakeHandler(_ => Xml(xml)));

		var items = await service.GetItemsFromSourceAsync(
			new RssSource("long", "Long", "https://example.com/feed", IsBuiltIn: true),
			TestContext.Current.CancellationToken);

		var summary = Assert.Single(items).Summary;
		Assert.True(summary.Length <= 241); // 240 + elipsis
		Assert.EndsWith("…", summary);
		Assert.DoesNotContain("final", summary); // Corta en el último espacio, no a mitad de todo
	}

	[Fact]
	public async Task GetItemsFromSourceAsync_ImageFromContentHtml_WhenNoEnclosureOrMedia()
	{
		var xml =
			"""
			<?xml version="1.0"?>
			<rss version="2.0"><channel><title>T</title>
			<item><title>Con foto</title><link>https://example.com/1/</link>
			<description>vacia</description>
			<content:encoded xmlns:content="http://purl.org/rss/1.0/modules/content/">&lt;p&gt;texto&lt;/p&gt;&lt;img src="https://example.com/inline.jpg" alt="f"&gt;</content:encoded>
			</item></channel></rss>
			""";
		var service = Create(new FakeHandler(_ => Xml(xml)));

		var items = await service.GetItemsFromSourceAsync(
			new RssSource("img", "Img", "https://example.com/feed", IsBuiltIn: true),
			TestContext.Current.CancellationToken);

		Assert.Equal("https://example.com/inline.jpg", Assert.Single(items).ImageUrl);
	}

	// ── Helpers ───────────────────────────────────────────────────────────────

	private static RssFeedService Create(FakeHandler handler)
		=> new(new HttpClient(handler) { BaseAddress = new Uri("https://example.com/") }, new KeyLocalizer());

	private static HttpResponseMessage Xml(string body)
		=> new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/rss+xml") };

	/// <summary>
	/// Localizador que devuelve la clave tal cual, para que los tests comprueben
	/// qué recurso se usó sin depender del idioma.
	/// </summary>
	private sealed class KeyLocalizer : IStringLocalizer<ObservApp.Resources.Strings.App>
	{
		public LocalizedString this[string name] => new(name, name);

		public LocalizedString this[string name, params object[] arguments]
			=> new(name, $"{name}:{string.Join(",", arguments)}");

		public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
	}

	private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
	{
		public List<string> Requests { get; } = [];

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Requests.Add(request.RequestUri!.ToString());
			return Task.FromResult(respond(request));
		}
	}
}
