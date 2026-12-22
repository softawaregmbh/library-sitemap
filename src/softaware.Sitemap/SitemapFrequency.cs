namespace softaware.Sitemap
{
    /// <summary>
    /// How frequently a page is likely to change. Search engines treat this as a hint.
    /// </summary>
    public enum SitemapFrequency
    {
        /// <summary>Archived pages.</summary>
        Never,
        /// <summary>Changes about once a year.</summary>
        Yearly,
        /// <summary>Changes about once a month.</summary>
        Monthly,
        /// <summary>Changes about once a week.</summary>
        Weekly,
        /// <summary>Changes about once a day.</summary>
        Daily,
        /// <summary>Changes about once an hour.</summary>
        Hourly,
        /// <summary>Changes with each access.</summary>
        Always,
    }
}
