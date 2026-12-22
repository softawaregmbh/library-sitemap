# Sitemap

## Example
``` csharp
using softaware.Sitemap;

var sitemap = new Sitemap();
sitemap.AddNode(new SitemapNode("https://www.example.com"));
var result = sitemap.GenerateSitemap();
```

Result:
``` xml
<urlset xmlns:xhtml="http://www.w3.org/1999/xhtml" 
		xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
	<url>
		<loc>https://www.example.com</loc>
	</url>
</urlset>
```

## Localized Sitemap
``` csharp
using softaware.Sitemap;

var sitemap = new Sitemap();

// Option 1) Specify alternates url:
sitemap.AddNode(new SitemapNode("https://www.example.com")
{
    Alternates = new List<(string, string)>
    {
        ("de", "https://www.example.com/de"),
        ("fr", "https://www.example.com/fr")
    }
});

// Option2 ) Using a callback function:
sitemap.AddNodes(SitemapNode.FromLocalized(
    new[] { "en", "de" }, 
    lang => new SitemapNode($"https://www.example.com/{lang}")));

var result = sitemap.GenerateSitemap();
```

Result:
``` xml
<urlset xmlns:xhtml="http://www.w3.org/1999/xhtml"
		xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">
	<url>
		<loc>https://www.example.com</loc>
		<xhtml:link rel="alternate" hreflang="de" href="https://www.example.com/de" />
		<xhtml:link rel="alternate" hreflang="fr" href="https://www.example.com/fr" />
	</url>
</urlset>
```

## Rules
- **URLs** (including alternates) must be absolute `http` or `https` URLs. With `Url.Action`, pass the `protocol` parameter to get one.
- **Encoding** is done by the library. URLs which are already encoded are not encoded again, and international domain names are converted to Punycode. A literal `%` followed by two hex digits (e.g. `/50%ab`) is treated as already encoded, so encode it yourself (`/50%25ab`).
- **`Priority`** must be between `0.0` and `1.0`.
- **`LastModified`** values with `DateTimeKind.Unspecified` (e.g. `new DateTime(2024, 7, 1)`, or often values from a database) are treated as UTC. Use `DateTimeKind.Local` for local times.
- **Size:** a sitemap can contain at most 50,000 URLs and 50 MB. Split larger ones into multiple `Sitemap` instances.

## Upgrading from 2.x to 3.0
These cases now throw an exception:

| Case | Exception |
|---|---|
| `SitemapNode` with a relative or non-http(s) URL | `ArgumentException` |
| `Priority` outside of 0.0 to 1.0 | `ArgumentOutOfRangeException` |
| `null` passed to `AddNode` / contained in `AddNodes` | `ArgumentNullException` / `ArgumentException` |
| Alternate with a relative or non-http(s) URL | `InvalidOperationException` in `GenerateSitemap` |
| More than 50,000 URLs or 50 MB | `InvalidOperationException` in `GenerateSitemap` |

The output changes in two cases:
- `Priority` is no longer rounded to one decimal place (`0.25` was written as `0.3`).
- International domain names are written as Punycode instead of being percent-encoded.

## Releasing
Publish a [GitHub release](https://github.com/softawaregmbh/library-sitemap/releases/new) with a tag like `v3.0.0` on `main`. The release workflow runs the tests and publishes the package with this version to nuget.org.
