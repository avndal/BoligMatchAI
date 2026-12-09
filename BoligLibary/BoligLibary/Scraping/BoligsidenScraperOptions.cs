using System;
using System.IO;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Configuration options for the Boligsiden scraper.
    /// </summary>
    public class BoligsidenScraperOptions
    {
        #region Properties
        /// <summary>
        /// Gets or sets the base URL for the target site.
        /// </summary>
        public string BaseUrl { get; set; } = "https://www.boligsiden.dk";

        /// <summary>
        /// Gets or sets the search path appended to the base URL.
        /// </summary>
        public string SearchPath { get; set; } = "/tilsalg/ejerlejlighed";

        /// <summary>
        /// Gets or sets a value indicating whether the browser runs headless.
        /// </summary>
        public bool Headless { get; set; } = false;

        /// <summary>
        /// Gets or sets the default timeout used for page operations.
        /// </summary>
        public TimeSpan DefaultTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Gets or sets the delay applied after navigation.
        /// </summary>
        public int PostNavigationDelayMs { get; set; } = 500;

        /// <summary>
        /// Gets or sets the maximum wait time for search results to appear.
        /// </summary>
        public TimeSpan SearchResultsReadyTimeout { get; set; } = TimeSpan.FromSeconds(12);

        /// <summary>
        /// Gets or sets a value indicating whether UI filter fallback is allowed.
        /// </summary>
        public bool AllowUiFilterFallback { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether interactive challenge solving is allowed.
        /// </summary>
        public bool AllowInteractiveChallengeSolve { get; set; } = true;

        /// <summary>
        /// Gets or sets the time allowed for solving an interactive challenge.
        /// </summary>
        public TimeSpan InteractiveChallengeSolveTimeout { get; set; } = TimeSpan.FromMinutes(2);

        /// <summary>
        /// Gets or sets a value indicating whether caching is enabled.
        /// </summary>
        public bool EnableCaching { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether search results are cached.
        /// </summary>
        public bool CacheSearchResults { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether property details are cached.
        /// </summary>
        public bool CachePropertyDetails { get; set; } = true;

        /// <summary>
        /// Gets or sets the time to keep cached entries before they expire.
        /// </summary>
        public TimeSpan CacheDuration { get; set; } = TimeSpan.FromHours(6);

        /// <summary>
        /// Gets or sets the maximum number of cached entries to keep per cache.
        /// </summary>
        public int CacheMaxEntries { get; set; } = 200;

        /// <summary>
        /// Gets or sets the cache directory. When null or empty, cache is in-memory only.
        /// </summary>
        public string? CacheDirectory { get; set; } = Path.Combine(AppContext.BaseDirectory, "scrape-cache");

        /// <summary>
        /// Gets the selector configuration used by the scraper.
        /// </summary>
        public BoligsidenSelectors Selectors { get; } = new();

        /// <summary>
        /// Gets the default timeout in milliseconds for Playwright operations.
        /// </summary>
        internal float TimeoutMs => (float)DefaultTimeout.TotalMilliseconds;
        #endregion

        #region Methods
        /// <summary>
        /// Creates a deep copy of the configured options.
        /// </summary>
        public BoligsidenScraperOptions Clone()
        {
            var clone = new BoligsidenScraperOptions
            {
                BaseUrl = BaseUrl,
                SearchPath = SearchPath,
                Headless = Headless,
                DefaultTimeout = DefaultTimeout,
                PostNavigationDelayMs = PostNavigationDelayMs,
                SearchResultsReadyTimeout = SearchResultsReadyTimeout,
                AllowUiFilterFallback = AllowUiFilterFallback,
                AllowInteractiveChallengeSolve = AllowInteractiveChallengeSolve,
                InteractiveChallengeSolveTimeout = InteractiveChallengeSolveTimeout,
                EnableCaching = EnableCaching,
                CacheSearchResults = CacheSearchResults,
                CachePropertyDetails = CachePropertyDetails,
                CacheDuration = CacheDuration,
                CacheMaxEntries = CacheMaxEntries,
                CacheDirectory = CacheDirectory
            };

            clone.Selectors.CopyFrom(Selectors);
            return clone;
        }

        /// <summary>
        /// Copies option values from the provided source instance.
        /// </summary>
        public void CopyFrom(BoligsidenScraperOptions source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            BaseUrl = source.BaseUrl;
            SearchPath = source.SearchPath;
            Headless = source.Headless;
            DefaultTimeout = source.DefaultTimeout;
            PostNavigationDelayMs = source.PostNavigationDelayMs;
            SearchResultsReadyTimeout = source.SearchResultsReadyTimeout;
            AllowUiFilterFallback = source.AllowUiFilterFallback;
            AllowInteractiveChallengeSolve = source.AllowInteractiveChallengeSolve;
            InteractiveChallengeSolveTimeout = source.InteractiveChallengeSolveTimeout;
            EnableCaching = source.EnableCaching;
            CacheSearchResults = source.CacheSearchResults;
            CachePropertyDetails = source.CachePropertyDetails;
            CacheDuration = source.CacheDuration;
            CacheMaxEntries = source.CacheMaxEntries;
            CacheDirectory = source.CacheDirectory;

            Selectors.CopyFrom(source.Selectors);
        }
        #endregion
    }

    /// <summary>
    /// CSS selectors used to locate elements on Boligsiden pages.
    /// </summary>
    public class BoligsidenSelectors
    {
        #region Properties
        /// <summary>
        /// Gets or sets the selector for search result cards.
        /// </summary>
        public string SearchCardSelector { get; set; } = "[data-testid='case-list-card'], [data-testid='search-result-card'], article[data-testid='search-result'], [data-testid='property-list-item']";

        /// <summary>
        /// Gets or sets the selector for the location search input.
        /// </summary>
        public string SearchInputSelector { get; set; } = "input[data-testid='search-input']";

        /// <summary>
        /// Gets or sets the selector for a listing address.
        /// </summary>
        public string AddressSelector { get; set; } = "[data-testid='search-result-address'], [data-testid='address'], a[data-testid='search-result-link'] h2, h2, div.font-bold";

        /// <summary>
        /// Gets or sets the selector for a listing price.
        /// </summary>
        public string PriceSelector { get; set; } = "[data-testid='search-result-price'], [data-testid='price'], [aria-label*='Pris'], span.font-bold:has-text('kr')";

        /// <summary>
        /// Gets or sets the selector for a listing size.
        /// </summary>
        public string SizeSelector { get; set; } = "[data-testid='search-result-size'], [data-testid='size'], [aria-label*='m\u00B2'], [aria-label*='m2'], div.flex-wrap span:has-text('m\u00B2'), div.flex-wrap span:has-text('m2')";

        /// <summary>
        /// Gets or sets the selector for a listing rooms count.
        /// </summary>
        public string RoomsSelector { get; set; } = "[data-testid='search-result-rooms'], [data-testid='rooms'], [aria-label*='v\u00E6relse'], [aria-label*='rum'], div.flex-wrap span:has-text('v\u00E6r')";

        /// <summary>
        /// Gets or sets the selector for a listing owner expenses.
        /// </summary>
        public string OwnerExpensesSelector { get; set; } = "[data-testid='owner-expenses'], [aria-label*='Ejerudgift'], div.flex-wrap span:has-text('kr./md')";

        /// <summary>
        /// Gets or sets the selector for a listing URL element.
        /// </summary>
        public string CardUrlSelector { get; set; } = "a[href^='/adresse/'], a[href*='/tilsalg'], a[href*='/salg']";

        /// <summary>
        /// Gets or sets the selector for listing images in search cards.
        /// </summary>
        public string CardImageSelector { get; set; } = "[data-testid='search-result-image'] img, picture img, img[src]";

        /// <summary>
        /// Gets or sets the selector for a listing zip code element.
        /// </summary>
        public string ZipSelector { get; set; } = "[data-testid='zip'], [aria-label*='postnummer']";

        /// <summary>
        /// Gets or sets the selector for a detail page address.
        /// </summary>
        public string DetailAddressSelector { get; set; } = "[data-testid='address'], h1";

        /// <summary>
        /// Gets or sets the selector for a detail page price.
        /// </summary>
        public string DetailPriceSelector { get; set; } = "[data-testid='price'], [aria-label*='Pris']";

        /// <summary>
        /// Gets or sets the selector for a detail page size.
        /// </summary>
        public string DetailSizeSelector { get; set; } = "[data-testid='size'], [aria-label*='m\u00B2'], [aria-label*='m2']";

        /// <summary>
        /// Gets or sets the selector for a detail page rooms count.
        /// </summary>
        public string DetailRoomsSelector { get; set; } = "[data-testid='rooms'], [aria-label*='v\u00E6relse'], [aria-label*='rum']";

        /// <summary>
        /// Gets or sets the selector for a detail page owner expenses.
        /// </summary>
        public string DetailOwnerExpensesSelector { get; set; } = "[data-testid='owner-expenses'], [aria-label*='Ejerudgift']";

        /// <summary>
        /// Gets or sets the selector for a detail page energy label.
        /// </summary>
        public string DetailEnergyLabelSelector { get; set; } = "[data-testid='energy-label']";

        /// <summary>
        /// Gets or sets the selector for a detail page year built value.
        /// </summary>
        public string DetailYearBuiltSelector { get; set; } = "[data-testid='year-built'], [aria-label*='Bygge\u00E5r']";

        /// <summary>
        /// Gets or sets the selector for a detail page realtor name.
        /// </summary>
        public string DetailRealtorSelector { get; set; } = "[data-testid='realtor-name'], [aria-label*='m\u00E6gler']";

        /// <summary>
        /// Gets or sets the selector for detail page gallery images.
        /// </summary>
        public string DetailImageSelector { get; set; } = "img[src*='boligsiden'], img[src*='images.boligsiden'], [data-testid='gallery-image'] img";
        #endregion

        #region Methods
        /// <summary>
        /// Creates a deep copy of the selectors.
        /// </summary>
        public BoligsidenSelectors Clone()
        {
            return new BoligsidenSelectors
            {
                SearchCardSelector = SearchCardSelector,
                SearchInputSelector = SearchInputSelector,
                AddressSelector = AddressSelector,
                PriceSelector = PriceSelector,
                SizeSelector = SizeSelector,
                RoomsSelector = RoomsSelector,
                OwnerExpensesSelector = OwnerExpensesSelector,
                CardUrlSelector = CardUrlSelector,
                CardImageSelector = CardImageSelector,
                ZipSelector = ZipSelector,
                DetailAddressSelector = DetailAddressSelector,
                DetailPriceSelector = DetailPriceSelector,
                DetailSizeSelector = DetailSizeSelector,
                DetailRoomsSelector = DetailRoomsSelector,
                DetailOwnerExpensesSelector = DetailOwnerExpensesSelector,
                DetailEnergyLabelSelector = DetailEnergyLabelSelector,
                DetailYearBuiltSelector = DetailYearBuiltSelector,
                DetailRealtorSelector = DetailRealtorSelector,
                DetailImageSelector = DetailImageSelector
            };
        }

        /// <summary>
        /// Copies selector values from the provided source instance.
        /// </summary>
        public void CopyFrom(BoligsidenSelectors source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            SearchCardSelector = source.SearchCardSelector;
            SearchInputSelector = source.SearchInputSelector;
            AddressSelector = source.AddressSelector;
            PriceSelector = source.PriceSelector;
            SizeSelector = source.SizeSelector;
            RoomsSelector = source.RoomsSelector;
            OwnerExpensesSelector = source.OwnerExpensesSelector;
            CardUrlSelector = source.CardUrlSelector;
            CardImageSelector = source.CardImageSelector;
            ZipSelector = source.ZipSelector;
            DetailAddressSelector = source.DetailAddressSelector;
            DetailPriceSelector = source.DetailPriceSelector;
            DetailSizeSelector = source.DetailSizeSelector;
            DetailRoomsSelector = source.DetailRoomsSelector;
            DetailOwnerExpensesSelector = source.DetailOwnerExpensesSelector;
            DetailEnergyLabelSelector = source.DetailEnergyLabelSelector;
            DetailYearBuiltSelector = source.DetailYearBuiltSelector;
            DetailRealtorSelector = source.DetailRealtorSelector;
            DetailImageSelector = source.DetailImageSelector;
        }
        #endregion
    }
}
