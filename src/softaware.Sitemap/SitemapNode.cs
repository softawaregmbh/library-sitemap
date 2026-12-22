using System;
using System.Linq;
using System.Collections.Generic;

namespace softaware.Sitemap
{
    /// <summary>
    /// A single URL of a sitemap.
    /// </summary>
    public sealed class SitemapNode
    {
        private string url;
        private decimal? priority;

        /// <summary>
        /// Creates a node for the given URL.
        /// </summary>
        /// <param name="url">An absolute http or https URL.</param>
        public SitemapNode(string url)
        {
            this.url = SitemapUrl.Validate(url, nameof(url));
        }

        /// <summary>
        /// How frequently the page is likely to change.
        /// </summary>
        public SitemapFrequency? Frequency { get; set; }

        /// <summary>
        /// The date of the last modification.
        /// Values with <see cref="DateTimeKind.Unspecified"/> are treated as UTC.
        /// </summary>
        public DateTime? LastModified { get; set; }

        /// <summary>
        /// The priority of this URL relative to other URLs of the site, from 0.0 to 1.0.
        /// </summary>
        public decimal? Priority
        {
            get => this.priority;
            set => this.priority = value < 0 || value > 1
                ? throw new ArgumentOutOfRangeException(nameof(value), value, "The priority must be between 0.0 and 1.0.")
                : value;
        }

        /// <summary>
        /// The absolute http or https URL. It may already be encoded.
        /// </summary>
        public string Url
        {
            get => this.url;
            set => this.url = SitemapUrl.Validate(value, nameof(value));
        }

        /// <summary>
        /// The localized versions of the page, as absolute http or https URLs.
        /// </summary>
        public IEnumerable<(string Language, string Url)> Alternates { get; set; } = new List<(string, string)>();

        /// <summary>
        /// Creates the nodes for all localized versions of a page.
        /// Each node gets all versions (including itself) as <see cref="Alternates"/>.
        /// </summary>
        public static IEnumerable<SitemapNode> FromLocalized(IEnumerable<LocalizedSitemapNode> nodes)
        {
            // Enumerate only once: a lazy enumerable could create new node instances each time.
            var localizedNodes = nodes.ToList();
            var alternates = localizedNodes.Select(n => (n.Language, n.Node.Url)).ToList();
            foreach (var node in localizedNodes)
            {
                node.Node.Alternates = alternates;
            }

            return localizedNodes.Select(n => n.Node).ToList();
        }

        /// <summary>
        /// Creates one node per language for a page.
        /// Each node gets all versions (including itself) as <see cref="Alternates"/>.
        /// </summary>
        public static IEnumerable<SitemapNode> FromLocalized(IEnumerable<string> languages, Func<string, SitemapNode> nodeSelector)
        {
            var urls = languages
                .Select(lang => new LocalizedSitemapNode(lang, nodeSelector(lang)))
                .ToList();

            return SitemapNode.FromLocalized(urls);
        }
    }
}
