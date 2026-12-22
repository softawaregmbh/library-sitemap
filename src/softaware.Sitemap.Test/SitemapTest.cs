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

        [Theory]
        [InlineData("/foo")]
        [InlineData("foo")]
        [InlineData("//www.example.com/foo")]
        [InlineData("ftp://www.example.com")]
        [InlineData("file:///foo")]
        [InlineData(" https://www.example.com")]
        public void NonAbsoluteHttpUrlThrows_Test(string url)
        {
            Assert.Equal("url", Assert.Throws<ArgumentException>(() => new SitemapNode(url)).ParamName);

            var node = new SitemapNode("https://www.example.com");
            Assert.Throws<ArgumentException>(() => node.Url = url);
            Assert.Equal("https://www.example.com", node.Url);

            var sitemap = new Sitemap();
            sitemap.AddNode(new SitemapNode("https://www.example.com")
            {
                Alternates = new List<(string, string)> { ("de", url) }
            });
            Assert.Throws<InvalidOperationException>(() => sitemap.GenerateSitemap());
        }

        [Theory]
        [InlineData("https://k\u00fcche.at", "https://xn--kche-0ra.at")]
        [InlineData("https://www.k\u00fcche.at:8080/k\u00fcche?q=\u00fc", "https://www.xn--kche-0ra.at:8080/k%C3%BCche?q=%C3%BC")]
        [InlineData("HTTPS://user@k\u00fcche.at/a@b", "HTTPS://user@xn--kche-0ra.at/a@b")]
        [InlineData("http://www.example.com/k\u00fcche", "http://www.example.com/k%C3%BCche")]
        [InlineData("http://[::1]:5000/a", "http://[::1]:5000/a")]
        public void InternationalDomainNamesAreConvertedToPunycode_Test(string url, string expected)
        {
            var sitemap = new Sitemap();
            sitemap.AddNode(new SitemapNode(url));

            Assert.Equal(expected, GetSingleValue(sitemap, "loc"));
        }

        [Theory]
        [InlineData("0", "0.0")]
        [InlineData("0.25", "0.25")]
        [InlineData("0.5", "0.5")]
        [InlineData("1", "1.0")]
        public void PriorityIsNotRounded_Test(string priority, string expected)
        {
            var sitemap = new Sitemap();
            sitemap.AddNode(new SitemapNode("https://www.example.com")
            {
                Priority = decimal.Parse(priority, CultureInfo.InvariantCulture)
            });

            Assert.Equal(expected, GetSingleValue(sitemap, "priority"));
        }

        [Fact]
        public void PriorityOutOfRangeThrows_Test()
        {
            var node = new SitemapNode("https://www.example.com") { Priority = 0.5m };

            Assert.Throws<ArgumentOutOfRangeException>(() => node.Priority = -0.1m);
            Assert.Throws<ArgumentOutOfRangeException>(() => node.Priority = 1.1m);
            Assert.Equal(0.5m, node.Priority);

            node.Priority = null;
            Assert.Null(node.Priority);
        }

        [Fact]
        public void AddingNullThrows_Test()
        {
            var sitemap = new Sitemap();

            Assert.Throws<ArgumentNullException>(() => sitemap.AddNode(null!));
            Assert.Throws<ArgumentException>(() => sitemap.AddNodes(new[] { new SitemapNode("https://www.example.com"), null! }));
            Assert.Equal(0, sitemap.Count);
        }

        [Fact]
        public void NodeCountIsLimited_Test()
        {
            var sitemap = new Sitemap();
            sitemap.AddNodes(Enumerable.Repeat(new SitemapNode("https://www.example.com"), Sitemap.MaxNodeCount));
            sitemap.GenerateSitemap();

            sitemap.AddNode(new SitemapNode("https://www.example.com"));
            Assert.Throws<InvalidOperationException>(() => sitemap.GenerateSitemap());
        }

        [Fact]
        public void SizeIsLimited_Test()
        {
            var node = new SitemapNode("https://www.example.com/" + new string('a', 60_000));
            var sitemap = new Sitemap();
            sitemap.AddNodes(Enumerable.Repeat(node, 800));
            sitemap.GenerateSitemap();

            sitemap.AddNodes(Enumerable.Repeat(node, 100));
            Assert.Throws<InvalidOperationException>(() => sitemap.GenerateSitemap());
        }

        private static string GetSingleValue(Sitemap sitemap, string elementName)
            => XDocument.Parse(sitemap.GenerateSitemap()).Descendants().Single(e => e.Name.LocalName == elementName).Value;
    }
}