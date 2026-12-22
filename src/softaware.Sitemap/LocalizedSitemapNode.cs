using System;

namespace softaware.Sitemap
{
    /// <summary>
    /// A <see cref="SitemapNode"/> for a specific language.
    /// </summary>
    public sealed class LocalizedSitemapNode
    {
        /// <summary>
        /// Creates a localized version of a page from an existing node.
        /// </summary>
        public LocalizedSitemapNode(string language, SitemapNode node)
        {
            this.Language = language ?? throw new ArgumentNullException(nameof(language));
            this.Node = node ?? throw new ArgumentNullException(nameof(node));
        }

        /// <summary>
        /// Creates a localized version of a page from an absolute http or https URL.
        /// </summary>
        public LocalizedSitemapNode(string language, string url)
            : this(language, new SitemapNode(url))
        {            
        }

        /// <summary>
        /// The language (and optional region) used for the hreflang attribute, e.g. "de" or "de-AT".
        /// </summary>
        public string Language { get; set; }

        /// <summary>
        /// The node of the localized page.
        /// </summary>
        public SitemapNode Node { get; set; }
    }
}
