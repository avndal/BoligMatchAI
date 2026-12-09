using System;
using System.Collections.Generic;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// API/frontend-friendly representation of <see cref="BoligsidenScraperOptions"/>.
    /// </summary>
    public sealed class BoligsidenScraperOptionsDto
    {
        #region Constructor
        /// <summary>
        /// Creates a new Data Transfer Object (DTO) populated with default values.
        /// </summary>
        public BoligsidenScraperOptionsDto()
        {
            var defaults = new BoligsidenScraperOptions();

            BaseUrl = defaults.BaseUrl;
            SearchPath = defaults.SearchPath;
            Headless = defaults.Headless;
            DefaultTimeoutSeconds = (int)Math.Round(defaults.DefaultTimeout.TotalSeconds);
            PostNavigationDelayMs = defaults.PostNavigationDelayMs;
            SearchResultsReadyTimeoutSeconds = (int)Math.Round(defaults.SearchResultsReadyTimeout.TotalSeconds);
            AllowUiFilterFallback = defaults.AllowUiFilterFallback;
            AllowInteractiveChallengeSolve = defaults.AllowInteractiveChallengeSolve;
            InteractiveChallengeSolveTimeoutSeconds = (int)Math.Round(defaults.InteractiveChallengeSolveTimeout.TotalSeconds);
            EnableCaching = defaults.EnableCaching;
            CacheSearchResults = defaults.CacheSearchResults;
            CachePropertyDetails = defaults.CachePropertyDetails;
            CacheDurationMinutes = (int)Math.Round(defaults.CacheDuration.TotalMinutes);
            CacheMaxEntries = defaults.CacheMaxEntries;
            CacheDirectory = defaults.CacheDirectory;
            Selectors = BoligsidenSelectorsDto.FromSelectors(defaults.Selectors);
        }
        #endregion

        #region Properties
        public string? BaseUrl { get; set; }
        public string? SearchPath { get; set; }
        public bool Headless { get; set; }
        public int DefaultTimeoutSeconds { get; set; }
        public int PostNavigationDelayMs { get; set; }
        public int SearchResultsReadyTimeoutSeconds { get; set; }
        public bool AllowUiFilterFallback { get; set; }
        public bool AllowInteractiveChallengeSolve { get; set; }
        public int InteractiveChallengeSolveTimeoutSeconds { get; set; }
        public bool EnableCaching { get; set; }
        public bool CacheSearchResults { get; set; }
        public bool CachePropertyDetails { get; set; }
        public int CacheDurationMinutes { get; set; }
        public int CacheMaxEntries { get; set; }
        public string? CacheDirectory { get; set; }
        public BoligsidenSelectorsDto? Selectors { get; set; }
        #endregion

        #region Methods
        /// <summary>
        /// Creates a DTO from an options instance.
        /// </summary>
        public static BoligsidenScraperOptionsDto FromOptions(BoligsidenScraperOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            return new BoligsidenScraperOptionsDto
            {
                BaseUrl = options.BaseUrl,
                SearchPath = options.SearchPath,
                Headless = options.Headless,
                DefaultTimeoutSeconds = (int)Math.Round(options.DefaultTimeout.TotalSeconds),
                PostNavigationDelayMs = options.PostNavigationDelayMs,
                SearchResultsReadyTimeoutSeconds = (int)Math.Round(options.SearchResultsReadyTimeout.TotalSeconds),
                AllowUiFilterFallback = options.AllowUiFilterFallback,
                AllowInteractiveChallengeSolve = options.AllowInteractiveChallengeSolve,
                InteractiveChallengeSolveTimeoutSeconds = (int)Math.Round(options.InteractiveChallengeSolveTimeout.TotalSeconds),
                EnableCaching = options.EnableCaching,
                CacheSearchResults = options.CacheSearchResults,
                CachePropertyDetails = options.CachePropertyDetails,
                CacheDurationMinutes = (int)Math.Round(options.CacheDuration.TotalMinutes),
                CacheMaxEntries = options.CacheMaxEntries,
                CacheDirectory = options.CacheDirectory,
                Selectors = BoligsidenSelectorsDto.FromSelectors(options.Selectors)
            };
        }

        /// <summary>
        /// Converts the DTO into a new options instance.
        /// </summary>
        public BoligsidenScraperOptions ToOptions()
        {
            var options = new BoligsidenScraperOptions
            {
                BaseUrl = (BaseUrl ?? string.Empty).Trim(),
                SearchPath = (SearchPath ?? string.Empty).Trim(),
                Headless = Headless,
                DefaultTimeout = TimeSpan.FromSeconds(DefaultTimeoutSeconds),
                PostNavigationDelayMs = PostNavigationDelayMs,
                SearchResultsReadyTimeout = TimeSpan.FromSeconds(SearchResultsReadyTimeoutSeconds),
                AllowUiFilterFallback = AllowUiFilterFallback,
                AllowInteractiveChallengeSolve = AllowInteractiveChallengeSolve,
                InteractiveChallengeSolveTimeout = TimeSpan.FromSeconds(InteractiveChallengeSolveTimeoutSeconds),
                EnableCaching = EnableCaching,
                CacheSearchResults = CacheSearchResults,
                CachePropertyDetails = CachePropertyDetails,
                CacheDuration = TimeSpan.FromMinutes(CacheDurationMinutes),
                CacheMaxEntries = CacheMaxEntries,
                CacheDirectory = string.IsNullOrWhiteSpace(CacheDirectory) ? null : CacheDirectory.Trim()
            };

            (Selectors ?? new BoligsidenSelectorsDto()).ApplyTo(options.Selectors);
            return options;
        }

        /// <summary>
        /// Validates the DTO and returns a list of human-readable errors.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                errors.Add("BaseUrl is required.");
            }

            if (string.IsNullOrWhiteSpace(SearchPath))
            {
                errors.Add("SearchPath is required.");
            }

            if (DefaultTimeoutSeconds <= 0)
            {
                errors.Add("DefaultTimeoutSeconds must be greater than 0.");
            }

            if (PostNavigationDelayMs < 0)
            {
                errors.Add("PostNavigationDelayMs must be 0 or greater.");
            }

            if (SearchResultsReadyTimeoutSeconds <= 0)
            {
                errors.Add("SearchResultsReadyTimeoutSeconds must be greater than 0.");
            }

            if (InteractiveChallengeSolveTimeoutSeconds <= 0)
            {
                errors.Add("InteractiveChallengeSolveTimeoutSeconds must be greater than 0.");
            }

            if (CacheDurationMinutes <= 0)
            {
                errors.Add("CacheDurationMinutes must be greater than 0.");
            }

            if (CacheMaxEntries < 0)
            {
                errors.Add("CacheMaxEntries must be 0 or greater.");
            }

            errors.AddRange((Selectors ?? new BoligsidenSelectorsDto()).Validate());
            return errors;
        }
        #endregion
    }

    /// <summary>
    /// API/frontend-friendly representation of <see cref="BoligsidenSelectors"/>.
    /// </summary>
    public sealed class BoligsidenSelectorsDto
    {
        #region Constructor
        /// <summary>
        /// Creates a new DTO populated with default values.
        /// </summary>
        public BoligsidenSelectorsDto()
        {
            var defaults = new BoligsidenScraperOptions().Selectors;

            SearchCardSelector = defaults.SearchCardSelector;
            SearchInputSelector = defaults.SearchInputSelector;
            AddressSelector = defaults.AddressSelector;
            PriceSelector = defaults.PriceSelector;
            SizeSelector = defaults.SizeSelector;
            RoomsSelector = defaults.RoomsSelector;
            OwnerExpensesSelector = defaults.OwnerExpensesSelector;
            CardUrlSelector = defaults.CardUrlSelector;
            CardImageSelector = defaults.CardImageSelector;
            ZipSelector = defaults.ZipSelector;
            DetailAddressSelector = defaults.DetailAddressSelector;
            DetailPriceSelector = defaults.DetailPriceSelector;
            DetailSizeSelector = defaults.DetailSizeSelector;
            DetailRoomsSelector = defaults.DetailRoomsSelector;
            DetailOwnerExpensesSelector = defaults.DetailOwnerExpensesSelector;
            DetailEnergyLabelSelector = defaults.DetailEnergyLabelSelector;
            DetailYearBuiltSelector = defaults.DetailYearBuiltSelector;
            DetailRealtorSelector = defaults.DetailRealtorSelector;
            DetailImageSelector = defaults.DetailImageSelector;
        }
        #endregion

        #region Properties
        public string? SearchCardSelector { get; set; }
        public string? SearchInputSelector { get; set; }
        public string? AddressSelector { get; set; }
        public string? PriceSelector { get; set; }
        public string? SizeSelector { get; set; }
        public string? RoomsSelector { get; set; }
        public string? OwnerExpensesSelector { get; set; }
        public string? CardUrlSelector { get; set; }
        public string? CardImageSelector { get; set; }
        public string? ZipSelector { get; set; }
        public string? DetailAddressSelector { get; set; }
        public string? DetailPriceSelector { get; set; }
        public string? DetailSizeSelector { get; set; }
        public string? DetailRoomsSelector { get; set; }
        public string? DetailOwnerExpensesSelector { get; set; }
        public string? DetailEnergyLabelSelector { get; set; }
        public string? DetailYearBuiltSelector { get; set; }
        public string? DetailRealtorSelector { get; set; }
        public string? DetailImageSelector { get; set; }
        #endregion

        #region Methods
        /// <summary>
        /// Creates a DTO from a selector instance.
        /// </summary>
        public static BoligsidenSelectorsDto FromSelectors(BoligsidenSelectors selectors)
        {
            if (selectors == null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }

            return new BoligsidenSelectorsDto
            {
                SearchCardSelector = selectors.SearchCardSelector,
                SearchInputSelector = selectors.SearchInputSelector,
                AddressSelector = selectors.AddressSelector,
                PriceSelector = selectors.PriceSelector,
                SizeSelector = selectors.SizeSelector,
                RoomsSelector = selectors.RoomsSelector,
                OwnerExpensesSelector = selectors.OwnerExpensesSelector,
                CardUrlSelector = selectors.CardUrlSelector,
                CardImageSelector = selectors.CardImageSelector,
                ZipSelector = selectors.ZipSelector,
                DetailAddressSelector = selectors.DetailAddressSelector,
                DetailPriceSelector = selectors.DetailPriceSelector,
                DetailSizeSelector = selectors.DetailSizeSelector,
                DetailRoomsSelector = selectors.DetailRoomsSelector,
                DetailOwnerExpensesSelector = selectors.DetailOwnerExpensesSelector,
                DetailEnergyLabelSelector = selectors.DetailEnergyLabelSelector,
                DetailYearBuiltSelector = selectors.DetailYearBuiltSelector,
                DetailRealtorSelector = selectors.DetailRealtorSelector,
                DetailImageSelector = selectors.DetailImageSelector
            };
        }

        /// <summary>
        /// Applies the DTO values to a selector instance.
        /// </summary>
        public void ApplyTo(BoligsidenSelectors selectors)
        {
            if (selectors == null)
            {
                throw new ArgumentNullException(nameof(selectors));
            }

            selectors.SearchCardSelector = (SearchCardSelector ?? string.Empty).Trim();
            selectors.SearchInputSelector = (SearchInputSelector ?? string.Empty).Trim();
            selectors.AddressSelector = (AddressSelector ?? string.Empty).Trim();
            selectors.PriceSelector = (PriceSelector ?? string.Empty).Trim();
            selectors.SizeSelector = (SizeSelector ?? string.Empty).Trim();
            selectors.RoomsSelector = (RoomsSelector ?? string.Empty).Trim();
            selectors.OwnerExpensesSelector = (OwnerExpensesSelector ?? string.Empty).Trim();
            selectors.CardUrlSelector = (CardUrlSelector ?? string.Empty).Trim();
            selectors.CardImageSelector = (CardImageSelector ?? string.Empty).Trim();
            selectors.ZipSelector = (ZipSelector ?? string.Empty).Trim();
            selectors.DetailAddressSelector = (DetailAddressSelector ?? string.Empty).Trim();
            selectors.DetailPriceSelector = (DetailPriceSelector ?? string.Empty).Trim();
            selectors.DetailSizeSelector = (DetailSizeSelector ?? string.Empty).Trim();
            selectors.DetailRoomsSelector = (DetailRoomsSelector ?? string.Empty).Trim();
            selectors.DetailOwnerExpensesSelector = (DetailOwnerExpensesSelector ?? string.Empty).Trim();
            selectors.DetailEnergyLabelSelector = (DetailEnergyLabelSelector ?? string.Empty).Trim();
            selectors.DetailYearBuiltSelector = (DetailYearBuiltSelector ?? string.Empty).Trim();
            selectors.DetailRealtorSelector = (DetailRealtorSelector ?? string.Empty).Trim();
            selectors.DetailImageSelector = (DetailImageSelector ?? string.Empty).Trim();
        }

        /// <summary>
        /// Validates the DTO and returns a list of human-readable errors.
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(SearchCardSelector))
            {
                errors.Add("Selectors.SearchCardSelector is required.");
            }

            if (string.IsNullOrWhiteSpace(SearchInputSelector))
            {
                errors.Add("Selectors.SearchInputSelector is required.");
            }

            return errors;
        }
        #endregion
    }
}
