using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace softaware.Sitemap
{
    internal static class SitemapUrl
    {
        private static readonly Regex HostRegex = new Regex(
            @"^(https?://(?:[^/\\?#@]*@)?)([^/\\?#:@]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Checks for an absolute http(s) URL, as required by the sitemap protocol.
        /// The scheme is checked explicitly because "/path" is a valid absolute file URI on Unix.
        /// </summary>
        public static bool IsAbsoluteHttpUrl(string url)
            => Uri.TryCreate(url, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && url.StartsWith(uri.Scheme + "://", StringComparison.OrdinalIgnoreCase);

        public static string Validate(string url, string paramName)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                throw new ArgumentNullException(paramName, "The URL must not be null or empty.");
            }

            if (!IsAbsoluteHttpUrl(url))
            {
                throw new ArgumentException($"The URL must be an absolute http or https URL, but was '{url}'.", paramName);
            }

            return url;
        }

        /// <summary>
        /// Escapes an absolute URL while preserving existing escape sequences, so that URLs which are
        /// already encoded (e.g. by Url.Action) are not encoded twice. International domain names are
        /// converted to Punycode, because search engines expect host names in ASCII form.
        /// </summary>
        public static string Escape(string url)
        {
            var asciiHostUrl = HostRegex.Replace(url, match =>
            {
                var host = match.Groups[2].Value;
                return match.Groups[1].Value + (host.Any(c => c > 127) ? new Uri(url).IdnHost : host);
            });

            // EscapeUriString turns every '%' into "%25"; revert that where it was part of a valid escape sequence.
            return Regex.Replace(Uri.EscapeUriString(asciiHostUrl), "%25([0-9A-Fa-f]{2})", "%$1");
        }
    }
}
