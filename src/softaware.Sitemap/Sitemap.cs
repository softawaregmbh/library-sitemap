using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace softaware.Sitemap
{
    /// <summary>
    /// Collects URLs and generates a sitemap XML from them (see https://www.sitemaps.org).
    /// </summary>
    public sealed class Sitemap
    {
        /// <summary>
        /// The maximum number of URLs in a single sitemap, as defined by the sitemap protocol.
        /// </summary>
        public const int MaxNodeCount = 50_000;

        /// <summary>
        /// The maximum size (UTF-8, uncompressed) of a single sitemap, as defined by the sitemap protocol.
        /// </summary>
        public const int MaxSizeInBytes = 52_428_800;

        private readonly List<SitemapNode> nodes = new List<SitemapNode>();

        /// <summary>
        /// Adds a single URL to the sitemap.
        /// </summary>
        public void AddNode(SitemapNode node)
            => this.nodes.Add(node ?? throw new ArgumentNullException(nameof(node)));

        /// <summary>
        /// Adds multiple URLs to the sitemap.
        /// </summary>
        public void AddNodes(IEnumerable<SitemapNode> nodes)
        {
            // Validate before adding, so that either all nodes are added or none.
            var newNodes = nodes.ToList();
            if (newNodes.Contains(null))
            {
                throw new ArgumentException("The nodes must not contain null.", nameof(nodes));
            }

            this.nodes.AddRange(newNodes);
        }

        /// <summary>
        /// The number of URLs in the sitemap.
        /// </summary>
        public int Count => this.nodes.Count;

        /// <summary>
        /// Generates the sitemap XML.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The sitemap exceeds <see cref="MaxNodeCount"/> or <see cref="MaxSizeInBytes"/>,
        /// or an alternate URL is not an absolute http or https URL.
        /// </exception>
        public string GenerateSitemap()
        {
            if (this.nodes.Count > MaxNodeCount)
            {
                throw new InvalidOperationException(
                    $"A sitemap must not contain more than {MaxNodeCount} URLs, but contains {this.nodes.Count}. Split it into multiple sitemaps.");
            }

            XNamespace xmlns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            XNamespace xhtml = "http://www.w3.org/1999/xhtml";

            XElement root = new XElement(
                xmlns + "urlset",
                new XAttribute(XNamespace.Xmlns + "xhtml", xhtml));

            foreach (SitemapNode node in nodes)
            {
                XElement urlElement = new XElement(
                    xmlns + "url",
                    new XElement(xmlns + "loc", SitemapUrl.Escape(node.Url)),
                    node.LastModified == null ? null : new XElement(
                        xmlns + "lastmod",
                        node.LastModified.Value.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture)),
                    node.Frequency == null ? null : new XElement(
                        xmlns + "changefreq",
                        node.Frequency.Value.ToString().ToLowerInvariant()),
                    node.Priority == null ? null : new XElement(
                        xmlns + "priority",
                        node.Priority.Value.ToString("0.0###########################", CultureInfo.InvariantCulture)),
                    node.Alternates?.Select(alt => new XElement(
                        xhtml + "link",
                        new XAttribute("rel", "alternate"),
                        new XAttribute("hreflang", alt.Language),
                        new XAttribute("href", EscapeAlternateUrl(node, alt.Language, alt.Url))
                    )));

                root.Add(urlElement);
            }

            var document = new XDocument(root);
            var result = document.ToString();

            var size = Encoding.UTF8.GetByteCount(result);
            if (size > MaxSizeInBytes)
            {
                throw new InvalidOperationException(
                    $"A sitemap must not be larger than {MaxSizeInBytes} bytes, but has {size} bytes. Split it into multiple sitemaps.");
            }

            return result;
        }

        private static string EscapeAlternateUrl(SitemapNode node, string language, string url)
        {
            if (!SitemapUrl.IsAbsoluteHttpUrl(url))
            {
                throw new InvalidOperationException(
                    $"The alternate URL '{url}' for language '{language}' of '{node.Url}' must be an absolute http or https URL.");
            }

            return SitemapUrl.Escape(url);
        }
    }
}
