using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace softaware.Sitemap.Test
{
    public class SitemapTest
    {
        [Fact]
        public void SimpleSitemap_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNode(new SitemapNode("https://www.example.com"));
            var result = sitemap.GenerateSitemap();

            var expected = File.ReadAllText("ExpectedResults/SimpleSitemap.xml");
            Assert.True(XNode.DeepEquals(XDocument.Parse(expected), XDocument.Parse(result)));
        }

        [Fact]
        public void SitemapWithAlternates_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNode(new SitemapNode("https://www.example.com")
            {
                Alternates = new List<(string, string)>
                {
                    ("de", "https://www.example.com/de"),
                    ("fr", "https://www.example.com/fr")
                }
            });
            var result = sitemap.GenerateSitemap();

            var expected = File.ReadAllText("ExpectedResults/SitemapWithAlternates.xml");
            Assert.True(XNode.DeepEquals(XDocument.Parse(expected), XDocument.Parse(result)));
        }

        [Fact]
        public void SitemapWithBidirectionalAlternates_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNodes(SitemapNode.FromLocalized(new List<LocalizedSitemapNode>
            {
                new LocalizedSitemapNode("en", new SitemapNode("https://www.example.com")),
                new LocalizedSitemapNode("de", new SitemapNode("https://www.example.com/de")),
            }));
            var result = sitemap.GenerateSitemap();

            var expected = File.ReadAllText("ExpectedResults/SitemapWithBidirectionalAlternates.xml");
            Assert.True(XNode.DeepEquals(XDocument.Parse(expected), XDocument.Parse(result)));
        }

        [Fact]
        public void SitemapWithMultipleAlternatesForOneLang_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNodes(SitemapNode.FromLocalized(new List<LocalizedSitemapNode>
            {
                new LocalizedSitemapNode("de", "https://www.example.com/de1"),
                new LocalizedSitemapNode("de", "https://www.example.com/de2"),
            }));
            var result = sitemap.GenerateSitemap();

            var expected = File.ReadAllText("ExpectedResults/SitemapWithMultipleAlternatesForOneLang.xml");
            Assert.True(XNode.DeepEquals(XDocument.Parse(expected), XDocument.Parse(result)));
        }

        [Fact]
        public void SitemapWithAlternatesUsingFunc_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNodes(SitemapNode.FromLocalized(
                new[] { "en", "de" }, 
                lang => new SitemapNode($"https://www.example.com/{lang}")));
            var result = sitemap.GenerateSitemap();

            var expected = File.ReadAllText("ExpectedResults/SitemapWithAlternatesUsingFunc.xml");
            Assert.True(XNode.DeepEquals(XDocument.Parse(expected), XDocument.Parse(result)));
        }

        [Theory]
        [InlineData("fi-FI")] // uses '.' as time separator
        [InlineData("th-TH")] // uses the Buddhist calendar
        [InlineData("ar-SA")] // uses the Hijri calendar
        public void LastModifiedIsCultureIndependent_Test(string culture)
        {
            var lastModified = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Utc);
            var sitemap = new Sitemap();
            sitemap.AddNode(new SitemapNode("https://www.example.com") { LastModified = lastModified });

            var previousCulture = CultureInfo.CurrentCulture;
            string result;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo(culture);
                result = sitemap.GenerateSitemap();
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }

            var value = XDocument.Parse(result).Descendants().Single(e => e.Name.LocalName == "lastmod").Value;
            var parsed = DateTimeOffset.ParseExact(value, "yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
            Assert.Equal(lastModified, parsed.UtcDateTime);
        }

        [Fact]
        public void FromLocalizedWithLazyEnumerable_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNodes(SitemapNode.FromLocalized(
                new[] { "en", "de" }.Select(lang => new LocalizedSitemapNode(lang, $"https://www.example.com/{lang}"))));
            var result = sitemap.GenerateSitemap();

            var expected = File.ReadAllText("ExpectedResults/SitemapWithAlternatesUsingFunc.xml");
            Assert.True(XNode.DeepEquals(XDocument.Parse(expected), XDocument.Parse(result)));
        }

        [Fact]
        public void MissingUrlReportsParameterName_Test()
        {
            Assert.Equal("url", Assert.Throws<ArgumentNullException>(() => new SitemapNode(null!)).ParamName);
        }

        [Theory]
        // Already encoded (e.g. by Url.Action): must not be encoded again
        [InlineData("https://www.example.com/k%C3%BCche?q=a%20b%26c", "https://www.example.com/k%C3%BCche?q=a%20b%26c")]
        [InlineData("https://www.example.com/100%25", "https://www.example.com/100%25")]
        [InlineData("https://www.example.com/%2541", "https://www.example.com/%2541")]
        // Not encoded
        [InlineData("https://www.example.com/küche?q=a b&c=d", "https://www.example.com/k%C3%BCche?q=a%20b&c=d")]
        // Mixed
        [InlineData("https://www.example.com/k%C3%BCche/tür", "https://www.example.com/k%C3%BCche/t%C3%BCr")]
        // Percent signs which are not part of an escape sequence
        [InlineData("https://www.example.com/100%", "https://www.example.com/100%25")]
        [InlineData("https://www.example.com/100%-off", "https://www.example.com/100%25-off")]
        public void UrlsAreEncodedExactlyOnce_Test(string url, string expected)
        {
            var sitemap = new Sitemap();
            sitemap.AddNodes(SitemapNode.FromLocalized(new List<LocalizedSitemapNode>
            {
                new LocalizedSitemapNode("de", url),
            }));

            var urlElement = XDocument.Parse(sitemap.GenerateSitemap()).Root!.Elements().Single();

            Assert.Equal(expected, urlElement.Elements().Single(e => e.Name.LocalName == "loc").Value);
            Assert.Equal(expected, urlElement.Elements().Single(e => e.Name.LocalName == "link").Attribute("href")!.Value);
        }
    }
}