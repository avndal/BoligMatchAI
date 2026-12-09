using System.Collections.Generic;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Represents a search result containing the final URL and listings.
    /// </summary>
    public class PropertySearchResult
    {
        #region Constructor
        /// <summary>
        /// Creates a new search result with the resolved URL and listings.
        /// </summary>
        public PropertySearchResult(string searchUrl, IReadOnlyList<PropertyListingData> listings)
        {
            SearchUrl = searchUrl;
            Listings = listings;
        }
        #endregion

        #region Properties
        /// <summary>
        /// Gets the search URL used to produce the results.
        /// </summary>
        public string SearchUrl { get; }

        /// <summary>
        /// Gets the listings returned by the search.
        /// </summary>
        public IReadOnlyList<PropertyListingData> Listings { get; }
        #endregion
    }
}
