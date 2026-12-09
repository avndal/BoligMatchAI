using System.Collections.Generic;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Represents a cached property search response, including the resolved search URL and listings.
    /// </summary>
    internal sealed class CachedSearchResult
    {
        /// <summary>
        /// Creates an empty cached search result.
        /// </summary>
        public CachedSearchResult()
        {
        }

        /// <summary>
        /// Gets or sets the resolved search URL used to obtain the listings.
        /// </summary>
        public string SearchUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the listings returned by the search.
        /// </summary>
        public List<PropertyListingData> Listings { get; set; } = new();
    }
}
