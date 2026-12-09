using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Defines filter inputs used to build a property search query.
    /// </summary>
    public class PropertySearchFilters
    {
        #region Properties
        /// <summary>
        /// Gets or sets the free-text location query.
        /// </summary>
        public string? Location { get; set; }

        /// <summary>
        /// Gets or sets the zip code filter list.
        /// </summary>
        public IEnumerable<int>? ZipCodes { get; set; }

        /// <summary>
        /// Gets or sets the minimum price filter.
        /// </summary>
        public decimal? MinPrice { get; set; }

        /// <summary>
        /// Gets or sets the maximum price filter.
        /// </summary>
        public decimal? MaxPrice { get; set; }

        /// <summary>
        /// Gets or sets the minimum rooms filter.
        /// </summary>
        public int? MinRooms { get; set; }

        /// <summary>
        /// Gets or sets the maximum rooms filter.
        /// </summary>
        public int? MaxRooms { get; set; }

        /// <summary>
        /// Gets or sets the minimum size filter.
        /// </summary>
        public int? MinSize { get; set; }

        /// <summary>
        /// Gets or sets the maximum size filter.
        /// </summary>
        public int? MaxSize { get; set; }

        /// <summary>
        /// Gets or sets the property type filter.
        /// </summary>
        public string? PropertyType { get; set; }

        /// <summary>
        /// Gets or sets the page number for pagination.
        /// </summary>
        public int Page { get; set; } = 1;
        #endregion

        #region Methods
        /// <summary>
        /// Builds a query string from the configured filters.
        /// </summary>
        internal string ToQueryString(bool includeLocation = true, bool includeZipCodes = true)
        {
            var parts = new List<string>();

            void AddString(string key, string? value)
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    parts.Add($"{key}={Uri.EscapeDataString(value)}");
                }
            }

            void AddInt(string key, int? value)
            {
                if (value.HasValue)
                {
                    parts.Add($"{key}={Uri.EscapeDataString(value.Value.ToString(CultureInfo.InvariantCulture))}");
                }
            }

            void AddDecimal(string key, decimal? value)
            {
                if (value.HasValue)
                {
                    parts.Add($"{key}={Uri.EscapeDataString(value.Value.ToString(CultureInfo.InvariantCulture))}");
                }
            }

            if (includeLocation)
            {
                AddString("q", Location);
            }
            AddInt("page", Page > 1 ? Page : null);
            AddDecimal("minPrice", MinPrice);
            AddDecimal("maxPrice", MaxPrice);
            AddInt("minRooms", MinRooms);
            AddInt("maxRooms", MaxRooms);
            AddInt("minSize", MinSize);
            AddInt("maxSize", MaxSize);
            AddString("type", PropertyType);

            if (includeZipCodes && ZipCodes != null && ZipCodes.Any())
            {
                parts.Add($"zipCodes={Uri.EscapeDataString(string.Join(',', ZipCodes))}");
            }

            return string.Join("&", parts);
        }
        #endregion
    }
}
