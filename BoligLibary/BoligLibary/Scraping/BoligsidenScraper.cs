using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Scrapes property listings and details from Boligsiden using Playwright.
    /// </summary>
    public class BoligsidenScraper : IAsyncDisposable
    {
        #region Instance fields
        private static readonly CultureInfo DanishCulture = new("da-DK");
        private static readonly Regex ZipRegex = new(@"(?<zip>\d{4})\s*(?<city>[\p{L}\s\-]+)?", RegexOptions.Compiled);
        private static readonly Regex CardAddressRegex = new(@"(?<address>[^\r\n]+,\s*\d{4}\s*[\p{L}\s\-]+)", RegexOptions.Compiled);
        private static readonly Regex CardPriceRegex = new(@"\b(?<price>\d[\d\.\s]*)\s*kr\.?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CardExpensesRegex = new(@"\b(?<expenses>\d[\d\.\s]*)\s*kr\.?/md\.?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CardSizeRegex = new(@"\b(?<size>\d[\d\.\s]*)\s*m(?:2|\u00b2)(?=\s|$)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CardRoomsRegex = new(@"\b(?<rooms>\d+)\s*(?:v(?:\u00e6|ae)r(?:else(?:r)?)?\.?|rum)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CardYearBuiltRegex = new(@"\b(?:Bygge\u00e5r|Opf\u00f8rt)\s*:?\s*(?<year>(?:18|19|20)\d{2})\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CardEnergyLabelRegex = new(@"\bEnergim(?:\u00e6|ae)rke\s*:?\s*(?<label>[A-G])\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex CardPricePerSquareMeterRegex = new(@"\bM(?:2|\u00b2)\s*pris\s*(?<ppsm>\d[\d\.\s]*)\s*kr\.?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly string[] KnownPropertyTypes =
        {
            "Villa",
            "R\u00e6kkehus",
            "Ejerlejlighed",
            "Lejlighed",
            "Villalejlighed",
            "Sommerhus",
            "Fritidsbolig",
            "Andelsbolig",
            "Landejendom"
        };

        private readonly BoligsidenScraperOptions _options;
        private readonly IPlaywright _playwright;
        private IBrowser _browser;
        private IBrowserContext _context;
        private readonly ScrapeCache? _searchCache;
        private readonly ScrapeCache? _detailCache;
        private readonly SemaphoreSlim _scrapeLock = new(1, 1);
        private bool _disposed;
        #endregion

        #region Constructor
        /// <summary>
        /// Initializes a scraper instance with browser dependencies.
        /// </summary>
        private BoligsidenScraper(IPlaywright playwright, IBrowser browser, IBrowserContext context, BoligsidenScraperOptions options)
        {
            _playwright = playwright;
            _browser = browser;
            _context = context;
            _options = options;

            if (options.EnableCaching)
            {
                var cacheDirectory = string.IsNullOrWhiteSpace(options.CacheDirectory)
                    ? null
                    : options.CacheDirectory.Trim();

                if (options.CacheSearchResults)
                {
                    var searchCachePath = BuildCacheFilePath(cacheDirectory, "search-cache.json");
                    _searchCache = new ScrapeCache(searchCachePath, options.CacheDuration, options.CacheMaxEntries);
                }

                if (options.CachePropertyDetails)
                {
                    var detailCachePath = BuildCacheFilePath(cacheDirectory, "detail-cache.json");
                    _detailCache = new ScrapeCache(detailCachePath, options.CacheDuration, options.CacheMaxEntries);
                }
            }
        }
        #endregion

        #region Methods
        /// <summary>
        /// Creates a scraper instance with optional configuration.
        /// </summary>
        public static async Task<BoligsidenScraper> CreateAsync(BoligsidenScraperOptions? options = null)
        {
            options ??= new BoligsidenScraperOptions();
            var playwright = await Playwright.CreateAsync();
            var browser = await CreateBrowserAsync(playwright, options);
            var context = await CreateContextAsync(browser);

            return new BoligsidenScraper(playwright, browser, context, options);
        }

        private static Task<IBrowser> CreateBrowserAsync(IPlaywright playwright, BoligsidenScraperOptions options)
        {
            return playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = options.Headless,
                Timeout = options.TimeoutMs
            });
        }

        private static Task<IBrowserContext> CreateContextAsync(IBrowser browser)
        {
            return browser.NewContextAsync(new BrowserNewContextOptions
            {
                Locale = "da-DK"
            });
        }

        private static bool IsCloudflareBlock(ScrapingBlockedException exception)
        {
            return string.Equals(exception.Blocker, "Cloudflare", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTargetClosed(PlaywrightException exception)
        {
            if (string.IsNullOrWhiteSpace(exception.Message))
            {
                return false;
            }

            return exception.Message.Contains("Target closed", StringComparison.OrdinalIgnoreCase) ||
                   exception.Message.Contains("Browser has been closed", StringComparison.OrdinalIgnoreCase) ||
                   exception.Message.Contains("Connection closed", StringComparison.OrdinalIgnoreCase);
        }

        private async Task ResetBrowserAsync()
        {
            try
            {
                await _context.CloseAsync();
            }
            catch
            {
                // ignored
            }

            try
            {
                await _browser.CloseAsync();
            }
            catch
            {
                // ignored
            }

            _browser = await CreateBrowserAsync(_playwright, _options);
            _context = await CreateContextAsync(_browser);
        }

        private async Task<T> ExecuteWithCloudflareRetryAsync<T>(Func<Task<T>> action)
        {
            await _scrapeLock.WaitAsync();
            try
            {
                var retried = false;
                while (true)
                {
                    try
                    {
                        return await action();
                    }
                    catch (ScrapingBlockedException ex) when (!retried && IsCloudflareBlock(ex))
                    {
                        retried = true;
                        await ResetBrowserAsync();
                    }
                    catch (PlaywrightException ex) when (!retried && IsTargetClosed(ex))
                    {
                        retried = true;
                        await ResetBrowserAsync();
                    }
                }
            }
            finally
            {
                _scrapeLock.Release();
            }
        }

        /// <summary>
        /// Builds the search URL for the given filters.
        /// </summary>
        public string BuildSearchUrl(PropertySearchFilters filters)
        {
            var baseUrl = _options.BaseUrl.TrimEnd('/');
            var searchPath = _options.SearchPath.Trim('/');
            var zip = ResolveSearchZip(filters);
            var useZipPath = zip.HasValue;
            var query = filters.ToQueryString(includeLocation: !useZipPath, includeZipCodes: !useZipPath);

            var pathSuffix = string.IsNullOrWhiteSpace(searchPath) ? string.Empty : $"/{searchPath}";
            var basePath = useZipPath
                ? $"/postnummer/{zip!.Value}{pathSuffix}"
                : pathSuffix;

            return string.IsNullOrWhiteSpace(query)
                ? $"{baseUrl}{basePath}"
                : $"{baseUrl}{basePath}?{query}";
        }

        private static int? ResolveSearchZip(PropertySearchFilters filters)
        {
            if (filters.ZipCodes != null)
            {
                var zipCodes = filters.ZipCodes.Where(zip => zip > 0).Distinct().ToArray();
                if (zipCodes.Length == 1)
                {
                    return zipCodes[0];
                }
                if (zipCodes.Length > 1)
                {
                    return null;
                }
            }

            var (zip, _) = ParseLocationFilter(filters.Location);
            return zip;
        }

        private static string? BuildCacheFilePath(string? directory, string fileName)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return null;
            }

            return Path.Combine(directory, fileName);
        }

        private bool TryGetCachedSearchResult(PropertySearchFilters filters, out PropertySearchResult result)
        {
            result = default!;
            if (_searchCache == null)
            {
                return false;
            }

            var key = BuildSearchFilterCacheKey(filters);
            if (!_searchCache.TryGet(key, out CachedSearchResult? cached) || cached == null || cached.Listings == null)
            {
                return false;
            }

            var searchUrl = string.IsNullOrWhiteSpace(cached.SearchUrl) ? BuildSearchUrl(filters) : cached.SearchUrl;
            result = new PropertySearchResult(searchUrl, cached.Listings);
            return true;
        }

        private bool TryGetCachedSearchResult(string searchUrl, out List<PropertyListingData> listings)
        {
            listings = new List<PropertyListingData>();
            if (_searchCache == null)
            {
                return false;
            }

            var key = BuildSearchUrlCacheKey(searchUrl);
            if (!_searchCache.TryGet(key, out CachedSearchResult? cached) || cached == null || cached.Listings == null)
            {
                return false;
            }

            listings = cached.Listings;
            return true;
        }

        private void CacheSearchResult(PropertySearchFilters filters, string searchUrl, List<PropertyListingData> listings)
        {
            if (_searchCache == null || listings.Count == 0)
            {
                return;
            }

            var key = BuildSearchFilterCacheKey(filters);
            _searchCache.Set(key, new CachedSearchResult { SearchUrl = searchUrl, Listings = listings });
        }

        private void CacheSearchResult(string resolvedUrl, string searchUrl, List<PropertyListingData> listings)
        {
            if (_searchCache == null || listings.Count == 0)
            {
                return;
            }

            var key = BuildSearchUrlCacheKey(resolvedUrl);
            _searchCache.Set(key, new CachedSearchResult { SearchUrl = searchUrl, Listings = listings });
        }

        private bool TryGetCachedPropertyDetails(string resolvedUrl, out PropertyListingData? cachedDetails)
        {
            cachedDetails = null;
            if (_detailCache == null)
            {
                return false;
            }

            var key = BuildDetailCacheKey(resolvedUrl);
            return _detailCache.TryGet(key, out cachedDetails) && cachedDetails != null;
        }

        private void CachePropertyDetails(string resolvedUrl, PropertyListingData model)
        {
            if (_detailCache == null || !HasMeaningfulDetails(model))
            {
                return;
            }

            var key = BuildDetailCacheKey(resolvedUrl);
            _detailCache.Set(key, model);
        }

        private string BuildSearchFilterCacheKey(PropertySearchFilters filters)
        {
            var zipCodes = filters.ZipCodes?.Where(zip => zip > 0).Distinct().OrderBy(zip => zip).ToArray()
                ?? Array.Empty<int>();

            var baseUrl = NormalizeCacheToken(_options.BaseUrl).TrimEnd('/');
            var searchPath = NormalizeCacheToken(_options.SearchPath).Trim('/');

            return string.Join("|", new[]
            {
                "search-filters",
                $"base={baseUrl}",
                $"path={searchPath}",
                $"loc={NormalizeCacheToken(filters.Location)}",
                $"zips={string.Join(",", zipCodes)}",
                $"minPrice={FormatDecimal(filters.MinPrice)}",
                $"maxPrice={FormatDecimal(filters.MaxPrice)}",
                $"minRooms={FormatInt(filters.MinRooms)}",
                $"maxRooms={FormatInt(filters.MaxRooms)}",
                $"minSize={FormatInt(filters.MinSize)}",
                $"maxSize={FormatInt(filters.MaxSize)}",
                $"type={NormalizeCacheToken(filters.PropertyType)}",
                $"page={filters.Page.ToString(CultureInfo.InvariantCulture)}"
            });
        }

        private static string BuildSearchUrlCacheKey(string resolvedUrl)
        {
            if (string.IsNullOrWhiteSpace(resolvedUrl))
            {
                return string.Empty;
            }

            var normalized = resolvedUrl.Trim();
            return $"search-url|{normalized}";
        }

        private static string BuildDetailCacheKey(string resolvedUrl)
        {
            if (string.IsNullOrWhiteSpace(resolvedUrl))
            {
                return string.Empty;
            }

            var normalized = resolvedUrl.Trim();
            return $"detail|{normalized}";
        }

        private static string NormalizeCacheToken(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
        }

        private static string FormatInt(int? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        private static string FormatDecimal(decimal? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        }

        private static bool HasMeaningfulDetails(PropertyListingData model)
        {
            return !string.IsNullOrWhiteSpace(model.Address) ||
                   model.Price > 0 ||
                   model.Size > 0 ||
                   model.NumberOfRooms > 0 ||
                   model.OwnerExpenses > 0 ||
                   (model.ImageUrls?.Count ?? 0) > 0;
        }

        /// <summary>
        /// Scrapes search results using the provided filters.
        /// </summary>
        public async Task<PropertySearchResult> ScrapeSearchResultsAsync(PropertySearchFilters filters)
        {
            if (TryGetCachedSearchResult(filters, out var cachedResult))
            {
                return cachedResult;
            }

            return await ExecuteWithCloudflareRetryAsync(async () =>
            {
                var page = await _context.NewPageAsync();
                try
                {
                    var directUrl = BuildSearchUrl(filters);
                    await NavigateAndPrepareAsync(page, directUrl, "search");
                    var listings = await ParseSearchResultsAsync(page);
                    listings = ApplyLocationFilters(listings, filters);
                    listings = ApplyAllFilters(listings, filters);

                    var allowUiFallback = _options.AllowUiFilterFallback && ResolveSearchZip(filters) == null;
                    if (allowUiFallback && listings.Count == 0 && !string.IsNullOrWhiteSpace(filters.Location))
                    {
                        var baseSearchUrl = GetBaseSearchUrl();
                        await NavigateAndPrepareAsync(page, baseSearchUrl, "search");
                        await ApplyFiltersAsync(page, filters);
                        listings = await ParseSearchResultsAsync(page);
                        listings = ApplyLocationFilters(listings, filters);
                        listings = ApplyAllFilters(listings, filters);
                    }

                    var result = new PropertySearchResult(page.Url, listings);
                    CacheSearchResult(filters, result.SearchUrl, listings);
                    return result;
                }
                finally
                {
                    await SafeClosePageAsync(page);
                }
            });
        }

        /// <summary>
        /// Scrapes search results using a direct search URL.
        /// </summary>
        public async Task<List<PropertyListingData>> ScrapeSearchResultsAsync(string searchUrl)
        {
            var resolvedUrl = NormalizeUrl(searchUrl) ?? searchUrl;
            if (TryGetCachedSearchResult(resolvedUrl, out var cachedListings))
            {
                return cachedListings;
            }

            return await ExecuteWithCloudflareRetryAsync(async () =>
            {
                var page = await _context.NewPageAsync();
                try
                {
                    await NavigateAndPrepareAsync(page, resolvedUrl, "search");
                    var listings = await ParseSearchResultsAsync(page);
                    CacheSearchResult(resolvedUrl, page.Url, listings);
                    return listings;
                }
                finally
                {
                    await SafeClosePageAsync(page);
                }
            });
        }

        /// <summary>
        /// Builds the base search URL without query parameters.
        /// </summary>
        private string GetBaseSearchUrl()
        {
            var baseUrl = _options.BaseUrl.TrimEnd('/');
            var path = _options.SearchPath.TrimStart('/');
            return $"{baseUrl}/{path}";
        }

        /// <summary>
        /// Applies filter values on the search page.
        /// </summary>
        private async Task ApplyFiltersAsync(IPage page, PropertySearchFilters filters)
        {
            


            if (!string.IsNullOrWhiteSpace(filters.Location))
            {
                await TryApplyLocationFilterAsync(page, filters.Location);
                await HandlePotentialCloudflareChallengeAsync(page, "search");
            }

            var query = filters.ToQueryString(includeLocation: false, includeZipCodes: false);
            if (!string.IsNullOrWhiteSpace(query))
            {
                var builder = new UriBuilder(page.Url);
                var currentQuery = builder.Query?.TrimStart('?') ?? string.Empty;
                var combined = string.IsNullOrWhiteSpace(currentQuery)
                    ? query
                    : string.Join("&", new[] { currentQuery, query }.Where(part => !string.IsNullOrWhiteSpace(part)));

                builder.Query = combined;

                await page.GotoAsync(builder.Uri.ToString(), new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.DOMContentLoaded,
                    Timeout = _options.TimeoutMs
                });
                await HandlePotentialCloudflareChallengeAsync(page, "search");
            }
        }

        /// <summary>
        /// Attempts to apply the location filter through the UI.
        /// </summary>
        private async Task TryApplyLocationFilterAsync(IPage page, string location)
        {
            try
            {
                var input = page.Locator(_options.Selectors.SearchInputSelector);
                if (await input.CountAsync() == 0)
                {
                    return;
                }

                var target = input.First;
                await target.ClickAsync(new LocatorClickOptions { Timeout = _options.TimeoutMs });
                await target.FillAsync(location, new LocatorFillOptions { Timeout = _options.TimeoutMs });
                await target.PressAsync("Enter", new LocatorPressOptions { Timeout = _options.TimeoutMs });

                await page.WaitForTimeoutAsync(5000); // vent 1 sekunder

                await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded, new PageWaitForLoadStateOptions
                {
                    Timeout = _options.TimeoutMs
                });
                await page.WaitForTimeoutAsync(_options.PostNavigationDelayMs);
               
            }
            catch (ScrapingBlockedException)
            {
                throw;
            }
            catch
            {
                // ignored
            }
        }


        /// <summary>
        /// Filters listings in memory to match the requested location.
        /// </summary>
        private List<PropertyListingData> ApplyLocationFilters(List<PropertyListingData> listings, PropertySearchFilters filters)
        {
            if (listings.Count == 0)
            {
                return listings;
            }

            var location = filters.Location;
            var hasLocation = !string.IsNullOrWhiteSpace(location);
            var zipCodes = filters.ZipCodes?.Where(zip => zip > 0).Distinct().ToArray();
            var hasZipCodes = zipCodes is { Length: > 0 };

            if (!hasLocation && !hasZipCodes)
            {
                return listings;
            }

            var allowedZips = hasZipCodes ? new HashSet<int>(zipCodes!) : null;
            var (searchZip, searchCity) = ParseLocationFilter(location);

            var filtered = new List<PropertyListingData>(listings.Count);
            foreach (var listing in listings)
            {
                if (MatchesLocation(listing, searchZip, searchCity, allowedZips))
                {
                    filtered.Add(listing);
                }
            }

            return filtered;
        }

        /// <summary>
        /// Filters listings in memory to match price, rooms, size, and property type filters.
        /// </summary>
        private static List<PropertyListingData> ApplyAllFilters(List<PropertyListingData> listings, PropertySearchFilters filters)
        {
            if (listings.Count == 0)
            {
                return listings;
            }

            var hasMinPrice = filters.MinPrice.HasValue;
            var hasMaxPrice = filters.MaxPrice.HasValue;
            var hasMinRooms = filters.MinRooms.HasValue;
            var hasMaxRooms = filters.MaxRooms.HasValue;
            var hasMinSize = filters.MinSize.HasValue;
            var hasMaxSize = filters.MaxSize.HasValue;
            var hasPropertyType = !string.IsNullOrWhiteSpace(filters.PropertyType);

            if (!hasMinPrice && !hasMaxPrice && !hasMinRooms && !hasMaxRooms && !hasMinSize && !hasMaxSize && !hasPropertyType)
            {
                return listings;
            }

            var filtered = new List<PropertyListingData>(listings.Count);
            foreach (var listing in listings)
            {
                // Only apply price filters if we have a valid price
                if (listing.Price > 0)
                {
                    if (hasMinPrice && listing.Price < filters.MinPrice!.Value)
                    {
                        continue;
                    }

                    if (hasMaxPrice && listing.Price > filters.MaxPrice!.Value)
                    {
                        continue;
                    }
                }

                // Only apply room filters if we have a valid room count
                if (listing.NumberOfRooms > 0)
                {
                    if (hasMinRooms && listing.NumberOfRooms < filters.MinRooms!.Value)
                    {
                        continue;
                    }

                    if (hasMaxRooms && listing.NumberOfRooms > filters.MaxRooms!.Value)
                    {
                        continue;
                    }
                }

                // Only apply size filters if we have a valid size
                if (listing.Size > 0)
                {
                    if (hasMinSize && listing.Size < filters.MinSize!.Value)
                    {
                        continue;
                    }

                    if (hasMaxSize && listing.Size > filters.MaxSize!.Value)
                    {
                        continue;
                    }
                }

                if (hasPropertyType && !string.IsNullOrWhiteSpace(listing.PropertyType))
                {
                    var listingType = listing.PropertyType.Trim();
                    var filterType = filters.PropertyType!.Trim();
                    if (!string.Equals(listingType, filterType, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                filtered.Add(listing);
            }

            return filtered;
        }

        /// <summary>
        /// Parses a location string into zip and city tokens.
        /// </summary>
        private static (int? zip, string? city) ParseLocationFilter(string? location)
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                return (null, null);
            }

            var trimmed = location.Trim();
            var (zip, city) = ExtractZipAndCity(trimmed);
            if (zip.HasValue)
            {
                return (zip, string.IsNullOrWhiteSpace(city) ? null : city);
            }

            return (null, trimmed);
        }

        /// <summary>
        /// Determines whether a listing matches the requested location filters.
        /// </summary>
        private static bool MatchesLocation(PropertyListingData listing, int? searchZip, string? searchCity, HashSet<int>? allowedZips)
        {
            var (listingZip, listingCity) = ExtractListingZipAndCity(listing);

            if (allowedZips != null && allowedZips.Count > 0)
            {
                if (!listingZip.HasValue || !allowedZips.Contains(listingZip.Value))
                {
                    return false;
                }
            }

            if (searchZip.HasValue)
            {
                return listingZip.HasValue && listingZip.Value == searchZip.Value;
            }

            if (!string.IsNullOrWhiteSpace(searchCity))
            {
                return ContainsLocationToken(listingCity, searchCity) ||
                       ContainsLocationToken(listing.Address, searchCity);
            }

            return true;
        }

        /// <summary>
        /// Extracts zip and city values from a listing or its address.
        /// </summary>
        private static (int? zip, string? city) ExtractListingZipAndCity(PropertyListingData listing)
        {
            int? zip = listing.ZipCode > 0 ? listing.ZipCode : null;
            var city = string.IsNullOrWhiteSpace(listing.City) ? null : listing.City.Trim();

            if ((!zip.HasValue || string.IsNullOrWhiteSpace(city)) && !string.IsNullOrWhiteSpace(listing.Address))
            {
                var parsed = ExtractZipAndCity(listing.Address);
                if (!zip.HasValue && parsed.zip.HasValue)
                {
                    zip = parsed.zip.Value;
                }

                if (string.IsNullOrWhiteSpace(city) && !string.IsNullOrWhiteSpace(parsed.city))
                {
                    city = parsed.city;
                }
            }

            return (zip, city);
        }

        /// <summary>
        /// Performs a culture-aware contains check for location tokens.
        /// </summary>
        private static bool ContainsLocationToken(string? value, string target)
        {
            if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(target))
            {
                return false;
            }

            return DanishCulture.CompareInfo.IndexOf(
                value,
                target,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
        }



        /// <summary>
        /// Parses listings from the current search results page.
        /// </summary>
        private async Task<List<PropertyListingData>> ParseSearchResultsAsync(IPage page)
        {
            
            await page.WaitForTimeoutAsync(_options.PostNavigationDelayMs);
            await HandlePotentialCloudflareChallengeAsync(page, "search");
            await WaitForSearchResultsReadyAsync(page);
            await EnsureLazyContentLoadedAsync(page);

            var cards = page.Locator(_options.Selectors.SearchCardSelector);
            var count = await cards.CountAsync();
            var listings = new List<PropertyListingData>();

            for (var i = 0; i < count; i++)
            {
                
                var card = cards.Nth(i);
                var listing = await ExtractListingSummaryAsync(card);
                if (listing != null)
                {
                    listing.Url ??= NormalizeUrl(await TryGetHrefAsync(card.Locator(_options.Selectors.CardUrlSelector)));
                    listing.ListingId ??= listing.Url?.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
                    if (!listing.PricePerSquareMeter.HasValue)
                    {
                        listing.PricePerSquareMeter = listing.Price > 0 && listing.Size > 0
                            ? Math.Round(listing.Price / Math.Max(listing.Size, 1), 2)
                            : null;
                    }

                    listings.Add(listing);
                }
            }

            return listings;
        }

        /// <summary>
        /// Waits until at least one search result card is available.
        /// </summary>
        private async Task WaitForSearchResultsReadyAsync(IPage page)
        {
            var cards = page.Locator(_options.Selectors.SearchCardSelector);
            var deadline = DateTimeOffset.UtcNow + _options.SearchResultsReadyTimeout;

            while (DateTimeOffset.UtcNow < deadline)
            {
                try
                {
                    if (await cards.CountAsync() > 0)
                    {
                        return;
                    }
                }
                catch
                {
                    // ignored
                }

                try
                {
                    await page.EvaluateAsync("() => window.scrollBy(0, 800)");
                }
                catch
                {
                    // ignored
                }

                await page.WaitForTimeoutAsync(250);
            }
        }

        /// <summary>
        /// Scrapes detailed listing data from a property page.
        /// </summary>
        public async Task<PropertyListingData?> ScrapePropertyDetailsAsync(string propertyUrl)
        {
            var resolvedUrl = NormalizeUrl(propertyUrl);
            if (string.IsNullOrWhiteSpace(resolvedUrl))
            {
                return null;
            }

            if (TryGetCachedPropertyDetails(resolvedUrl, out var cachedDetails))
            {
                return cachedDetails;
            }

            return await ExecuteWithCloudflareRetryAsync(async () =>
            {
                var page = await _context.NewPageAsync();
                try
                {
                    await page.GotoAsync(resolvedUrl, new PageGotoOptions
                    {
                        WaitUntil = WaitUntilState.DOMContentLoaded,
                        Timeout = _options.TimeoutMs
                    });
                    await HandlePotentialCloudflareChallengeAsync(page, "detail");
                    await page.WaitForTimeoutAsync(_options.PostNavigationDelayMs);

                    var model = new PropertyListingData
                    {
                        Url = resolvedUrl
                    };

                    model.Address = await TryGetTextAsync(page.Locator(_options.Selectors.DetailAddressSelector));
                    model.Price = ParsePrice(await TryGetTextAsync(page.Locator(_options.Selectors.DetailPriceSelector)));
                    model.Size = ParseSize(await TryGetTextAsync(page.Locator(_options.Selectors.DetailSizeSelector)));
                    model.NumberOfRooms = ParseRooms(await TryGetTextAsync(page.Locator(_options.Selectors.DetailRoomsSelector)));
                    model.OwnerExpenses = ParsePrice(await TryGetTextAsync(page.Locator(_options.Selectors.DetailOwnerExpensesSelector)));
                    model.EnergyLabel = await TryGetTextAsync(page.Locator(_options.Selectors.DetailEnergyLabelSelector));
                    model.YearBuilt = ParseYear(await TryGetTextAsync(page.Locator(_options.Selectors.DetailYearBuiltSelector)));
                    model.RealtorName = await TryGetTextAsync(page.Locator(_options.Selectors.DetailRealtorSelector));
                    model.Description = await TryGetTextAsync(page.Locator("article"));
                    model.ImageUrls = await ExtractImagesAsync(page, _options.Selectors.DetailImageSelector);

                    var (zip, city) = ExtractZipAndCity(model.Address);
                    if (zip.HasValue)
                    {
                        model.ZipCode = zip.Value;
                    }
                    model.City ??= city;

                    model.PricePerSquareMeter = model.Price > 0 && model.Size > 0
                        ? Math.Round(model.Price / Math.Max(model.Size, 1), 2)
                        : null;

                    await MergeJsonLdAsync(page, model);

                    await PopulateFallbackDetailsAsync(page, model);

                    CachePropertyDetails(resolvedUrl, model);
                    return model;
                }
                finally
                {
                    await SafeClosePageAsync(page);
                }
            });
        }

        /// <summary>
        /// Navigates to a URL and performs required preparation steps.
        /// </summary>
        private async Task NavigateAndPrepareAsync(IPage page, string url, string operationName)
        {
            await page.GotoAsync(url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.DOMContentLoaded,
                Timeout = _options.TimeoutMs
            });

            await HandlePotentialCloudflareChallengeAsync(page, operationName);
            await TryDeclineCookieBannerAsync(page);
            await page.WaitForTimeoutAsync(_options.PostNavigationDelayMs);
        }

        /// <summary>
        /// Attempts to dismiss the cookie banner if present.
        /// </summary>
        private async Task TryDeclineCookieBannerAsync(IPage page)
        {
            try
            {
                await page.Locator("#didomi-notice-disagree-button")
                    .ClickAsync(new LocatorClickOptions { Timeout = 1000 });
            }
            catch
            {
                // ignored
            }
        }

        /// <summary>
        /// Safely closes a page without surfacing teardown errors.
        /// </summary>
        private static async Task SafeClosePageAsync(IPage page)
        {
            try
            {
                await page.CloseAsync();
            }
            catch
            {
                // ignored
            }
        }

        /// <summary>
        /// Checks for and handles Cloudflare challenge pages.
        /// </summary>
        private async Task HandlePotentialCloudflareChallengeAsync(IPage page, string operationName)
        {
            if (!await IsCloudflareChallengeAsync(page))
            {
                return;
            }

            if (_options.AllowInteractiveChallengeSolve && !_options.Headless)
            {
                var deadline = DateTimeOffset.UtcNow + _options.InteractiveChallengeSolveTimeout;
                while (DateTimeOffset.UtcNow < deadline)
                {
                    await page.WaitForTimeoutAsync(1000);
                    if (!await IsCloudflareChallengeAsync(page))
                    {
                        return;
                    }
                }
            }

            throw new ScrapingBlockedException(
                $"Blocked by Cloudflare challenge during {operationName}.",
                url: page.Url,
                blocker: "Cloudflare");
        }

        /// <summary>
        /// Determines whether the current page is a Cloudflare challenge.
        /// </summary>
        private static async Task<bool> IsCloudflareChallengeAsync(IPage page)
        {
            try
            {
                var url = page.Url ?? string.Empty;
                if (url.Contains("/cdn-cgi/", StringComparison.OrdinalIgnoreCase) ||
                    url.Contains("challenges.cloudflare.com", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var challengeElements = page.Locator("#challenge-form, div[id*='cf-challenge']");
                if (await challengeElements.CountAsync() > 0)
                {
                    return true;
                }

                var title = await page.TitleAsync();
                if (title.Contains("Just a moment", StringComparison.OrdinalIgnoreCase) ||
                    title.Contains("Attention Required", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var bodyText = await page.InnerTextAsync("body");
                if (bodyText.Contains("Cloudflare", StringComparison.OrdinalIgnoreCase) &&
                    bodyText.Contains("Checking your browser", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            catch
            {
                // ignored
            }

            return false;
        }

        /// <summary>
        /// Extracts listing summary data from a search result card.
        /// </summary>
        private async Task<PropertyListingData?> ExtractListingSummaryAsync(ILocator card)
        {
            var address = NormalizeAddress(await TryGetTextAsync(card.Locator(_options.Selectors.AddressSelector)));
            var priceText = await TryGetTextAsync(card.Locator(_options.Selectors.PriceSelector));
            var sizeText = await TryGetTextAsync(card.Locator(_options.Selectors.SizeSelector));
            var roomsText = await TryGetTextAsync(card.Locator(_options.Selectors.RoomsSelector));
            var expensesText = await TryGetTextAsync(card.Locator(_options.Selectors.OwnerExpensesSelector));
            var zipText = await TryGetTextAsync(card.Locator(_options.Selectors.ZipSelector));

            if (IsClearlyNotSalePrice(priceText))
            {
                priceText = null;
            }

            var price = ParsePrice(priceText);
            var size = ParseSize(sizeText);
            var rooms = ParseRooms(roomsText);
            var expenses = ParsePrice(expensesText);
            int? yearBuilt = null;
            decimal? pricePerSquareMeter = null;
            string? propertyType = null;
            string? energyLabel = null;

            if (string.IsNullOrWhiteSpace(address) || price == 0 || size == 0 || rooms == 0 ||
                !yearBuilt.HasValue || !pricePerSquareMeter.HasValue ||
                string.IsNullOrWhiteSpace(propertyType) || string.IsNullOrWhiteSpace(energyLabel))
            {
                var cardText = await TryGetTextAsync(card);
                if (!string.IsNullOrWhiteSpace(cardText))
                {
                    if (string.IsNullOrWhiteSpace(address))
                    {
                        address = NormalizeAddress(ExtractFirstGroup(cardText, CardAddressRegex, "address"));
                    }
                    if (price == 0)
                    {
                        price = ParsePrice(ExtractFirstGroup(cardText, CardPriceRegex, "price"));
                    }
                    if (expenses == 0)
                    {
                        expenses = ParsePrice(ExtractFirstGroup(cardText, CardExpensesRegex, "expenses"));
                    }
                    if (size == 0)
                    {
                        size = ParseSize(ExtractFirstGroup(cardText, CardSizeRegex, "size"));
                    }
                    if (rooms == 0)
                    {
                        rooms = ParseRooms(ExtractFirstGroup(cardText, CardRoomsRegex, "rooms"));
                    }

                    if (!yearBuilt.HasValue)
                    {
                        var yearText = ExtractFirstGroup(cardText, CardYearBuiltRegex, "year");
                        yearBuilt = ParseYear(yearText);
                    }

                    if (!pricePerSquareMeter.HasValue)
                    {
                        pricePerSquareMeter = ParsePrice(ExtractFirstGroup(cardText, CardPricePerSquareMeterRegex, "ppsm"));
                    }

                    if (string.IsNullOrWhiteSpace(propertyType))
                    {
                        propertyType = KnownPropertyTypes.FirstOrDefault(type =>
                            cardText.Contains(type, StringComparison.OrdinalIgnoreCase));
                    }

                    if (string.IsNullOrWhiteSpace(energyLabel))
                    {
                        energyLabel = ExtractFirstGroup(cardText, CardEnergyLabelRegex, "label");
                    }
                }

                if (string.IsNullOrWhiteSpace(address))
                {
                    try
                    {
                        var alt = await card.Locator("img[alt]").First.GetAttributeAsync("alt");
                        address = NormalizeAddress(CleanAltToAddress(alt));
                    }
                    catch
                    {
                        // ignored
                    }
                }

                if (string.IsNullOrWhiteSpace(energyLabel))
                {
                    var labelText = await TryGetTextAsync(card.Locator("svg title"));
                    if (!string.IsNullOrWhiteSpace(labelText))
                    {
                        energyLabel = ExtractFirstGroup(labelText, CardEnergyLabelRegex, "label");
                    }
                }
            }

            var (zip, city) = ExtractZipAndCity(address) is var parsed && parsed.zip.HasValue
                ? parsed
                : ExtractZipAndCity(zipText);

            var imageUrls = await ExtractCardImageUrlsAsync(card);

            return new PropertyListingData
            {
                Address = address,
                City = city,
                ZipCode = zip ?? 0,
                Price = price,
                PricePerSquareMeter = pricePerSquareMeter is > 0 ? pricePerSquareMeter : null,
                Size = size,
                NumberOfRooms = rooms,
                OwnerExpenses = expenses,
                YearBuilt = yearBuilt,
                PropertyType = propertyType,
                EnergyLabel = energyLabel,
                ImageUrls = imageUrls
            };
        }

        /// <summary>
        /// Determines whether the text is clearly not a sale price.
        /// </summary>
        private static bool IsClearlyNotSalePrice(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var normalized = text.ToLowerInvariant();
            return (normalized.Contains("m\u00b2") || normalized.Contains("m2")) && normalized.Contains("pris") ||
                   normalized.Contains("kr./md") ||
                   normalized.Contains("kr./m") ||
                   normalized.Contains("pr. m");
        }

        /// <summary>
        /// Extracts the first matching regex group from the provided text.
        /// </summary>
        private static string? ExtractFirstGroup(string text, Regex regex, string groupName)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var match = regex.Match(text);
            if (!match.Success)
            {
                return null;
            }

            return match.Groups[groupName].Success ? match.Groups[groupName].Value.Trim() : null;
        }

        /// <summary>
        /// Cleans an image alt text into a normalized address candidate.
        /// </summary>
        private static string? CleanAltToAddress(string? alt)
        {
            if (string.IsNullOrWhiteSpace(alt))
            {
                return null;
            }

            var cleaned = alt.Trim();
            var marker = " p\u00e5 ";
            var index = cleaned.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && index + marker.Length < cleaned.Length)
            {
                cleaned = cleaned[(index + marker.Length)..].Trim();
            }

            return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
        }

        /// <summary>
        /// Normalizes address text to a consistent format.
        /// </summary>
        private static string? NormalizeAddress(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var parts = raw
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Trim())
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .ToList();

            if (parts.Count == 0)
            {
                return null;
            }

            var filtered = parts
                .Where(part => !LooksLikePriceLine(part))
                .ToList();

            var lines = filtered.Count > 0 ? filtered : parts;
            return string.Join(Environment.NewLine, lines);
        }

        /// <summary>
        /// Determines whether a text line appears to contain a price.
        /// </summary>
        private static bool LooksLikePriceLine(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            var normalized = text.Trim().ToLowerInvariant();
            if (normalized.Contains("pris"))
            {
                return true;
            }

            var digitCount = normalized.Count(char.IsDigit);
            return digitCount >= 3 && normalized.Contains("kr");
        }

        /// <summary>
        /// Merges JSON-LD data from the page into the model.
        /// </summary>
        private async Task MergeJsonLdAsync(IPage page, PropertyListingData model)
        {
            var scripts = page.Locator("script[type='application/ld+json']");
            var count = await scripts.CountAsync();

            for (var i = 0; i < count; i++)
            {
                var raw = await TryGetTextAsync(scripts.Nth(i));
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                try
                {
                    using var doc = JsonDocument.Parse(raw);
                    MergeFromJsonElement(doc.RootElement, model);
                }
                catch (JsonException)
                {
                    // Skip invalid JSON blocks quietly.
                }
            }
        }

        /// <summary>
        /// Merges a JSON element into the listing model.
        /// </summary>
        private void MergeFromJsonElement(JsonElement element, PropertyListingData model)
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                {
                    MergeFromJsonElement(item, model);
                }
                return;
            }

            if (element.TryGetProperty("@type", out var typeProperty))
            {
                var type = typeProperty.GetString() ?? string.Empty;
                if (type.Contains("Offer", StringComparison.OrdinalIgnoreCase))
                {
                    if (element.TryGetProperty("price", out var priceElement) && priceElement.TryGetDecimal(out var price))
                    {
                        model.Price = price;
                    }
                }

                if (type.Contains("Residence", StringComparison.OrdinalIgnoreCase) ||
                    type.Contains("Apartment", StringComparison.OrdinalIgnoreCase) ||
                    type.Contains("House", StringComparison.OrdinalIgnoreCase))
                {
                    if (element.TryGetProperty("address", out var address))
                    {
                        if (address.TryGetProperty("streetAddress", out var street))
                        {
                            model.Address ??= street.GetString();
                        }

                        if (address.TryGetProperty("postalCode", out var zipCode) &&
                            int.TryParse(zipCode.GetString(), out var parsedZip))
                        {
                            model.ZipCode = parsedZip;
                        }

                        if (address.TryGetProperty("addressLocality", out var city) && !string.IsNullOrWhiteSpace(city.GetString()))
                        {
                            model.City ??= city.GetString();
                        }
                    }

                    if (element.TryGetProperty("numberOfRoomsTotal", out var roomsElement) &&
                        roomsElement.TryGetInt32(out var rooms))
                    {
                        model.NumberOfRooms = rooms;
                    }

                    if (element.TryGetProperty("floorSize", out var sizeElement) &&
                        sizeElement.TryGetProperty("value", out var sizeValue) &&
                        sizeValue.TryGetDouble(out var size))
                    {
                        model.Size = (int)Math.Round(size);
                    }
                }

                if (type.Contains("Product", StringComparison.OrdinalIgnoreCase) &&
                    element.TryGetProperty("name", out var nameElement) &&
                    !string.IsNullOrWhiteSpace(nameElement.GetString()))
                {
                    model.PropertyType ??= nameElement.GetString();
                }
            }
        }

        /// <summary>
        /// Populates any missing fields using fallback selectors.
        /// </summary>
        private async Task PopulateFallbackDetailsAsync(IPage page, PropertyListingData model)
        {
            if (model.Price <= 0)
            {
                var priceText = await TryGetTextAsync(page.Locator("h2:has-text('kr')"));
                model.Price = ParsePrice(priceText);
            }

            if (model.OwnerExpenses <= 0)
            {
                var ownerText = await TryExtractValueByLabelAsync(page, "Ejerudgift");
                model.OwnerExpenses = ParsePrice(ownerText);
            }

            if (model.Size <= 0)
            {
                var sizeText = await TryExtractValueByLabelAsync(page, "Boligareal");
                model.Size = ParseSize(sizeText);
            }

            if (model.NumberOfRooms <= 0)
            {
                var roomsText = await TryExtractValueByLabelAsync(page, "v\u00e6relser");
                if (string.IsNullOrWhiteSpace(roomsText))
                {
                    roomsText = await TryExtractValueByLabelAsync(page, "v\u00e6relse");
                }
                model.NumberOfRooms = ParseRooms(roomsText);
            }

            if (!model.YearBuilt.HasValue)
            {
                var yearText = await TryExtractValueByLabelAsync(page, "Bygge\u00e5r") ??
                               await TryExtractValueByLabelAsync(page, "Opf\u00f8rt");
                var parsedYear = ParseYear(yearText);
                if (parsedYear.HasValue)
                {
                    model.YearBuilt = parsedYear;
                }
            }

            if (string.IsNullOrWhiteSpace(model.PropertyType))
            {
                model.PropertyType = await TryExtractPropertyTypeAsync(page);
            }

            if (!model.PricePerSquareMeter.HasValue)
            {
                var pricePerSquareMeterText =
                    await TryExtractValueByLabelAsync(page, "M\u00b2 pris") ??
                    await TryExtractValueByLabelAsync(page, "m\u00b2 pris") ??
                    await TryExtractValueByLabelAsync(page, "m2 pris");

                var parsed = ParsePrice(pricePerSquareMeterText);
                if (parsed > 0)
                {
                    model.PricePerSquareMeter = parsed;
                }
            }

            if (model.Size <= 0 || model.NumberOfRooms <= 0 || !model.YearBuilt.HasValue || !model.PricePerSquareMeter.HasValue)
            {
                try
                {
                    var bodyText = await page.InnerTextAsync("body");
                    if (!string.IsNullOrWhiteSpace(bodyText))
                    {
                        if (model.Size <= 0)
                        {
                            model.Size = ParseSize(ExtractFirstGroup(bodyText, CardSizeRegex, "size"));
                        }

                        if (model.NumberOfRooms <= 0)
                        {
                            model.NumberOfRooms = ParseRooms(ExtractFirstGroup(bodyText, CardRoomsRegex, "rooms"));
                        }

                        if (!model.YearBuilt.HasValue)
                        {
                            model.YearBuilt = ParseYear(ExtractFirstGroup(bodyText, CardYearBuiltRegex, "year"));
                        }

                        if (!model.PricePerSquareMeter.HasValue)
                        {
                            var parsedPpsm = ParsePrice(ExtractFirstGroup(bodyText, CardPricePerSquareMeterRegex, "ppsm"));
                            if (parsedPpsm > 0)
                            {
                                model.PricePerSquareMeter = parsedPpsm;
                            }
                        }
                    }
                }
                catch
                {
                    // ignored
                }
            }

            if (model.Price > 0 && model.Size > 0)
            {
                model.PricePerSquareMeter ??= Math.Round(model.Price / Math.Max(model.Size, 1), 2);
            }
        }

        /// <summary>
        /// Scrolls to trigger lazy-loaded content.
        /// </summary>
        private static async Task EnsureLazyContentLoadedAsync(IPage page)
        {
            // Trigger lazy-loaded cards by scrolling to the bottom.
            await page.EvaluateAsync("() => window.scrollTo(0, document.body.scrollHeight)");
            await page.WaitForTimeoutAsync(250);
        }

        /// <summary>
        /// Attempts to extract a value that follows a label on the page.
        /// </summary>
        private static async Task<string?> TryExtractValueByLabelAsync(IPage page, string label)
        {
            try
            {
                var locator = page.GetByText(label, new PageGetByTextOptions { Exact = false });
                var count = await locator.CountAsync();
                for (var i = 0; i < count; i++)
                {
                    var current = locator.Nth(i);
                    var text = await current.InnerTextAsync(new LocatorInnerTextOptions { Timeout = 1500 });
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        var extracted = ExtractValueFromLabelText(text, label);
                        if (!string.IsNullOrWhiteSpace(extracted))
                        {
                            return extracted;
                        }
                    }

                    var sibling = await current.EvaluateAsync<string?>(@"(node) => {
                        if (node.nextElementSibling && node.nextElementSibling.textContent) {
                            return node.nextElementSibling.textContent.trim();
                        }
                        const parent = node.parentElement;
                        if (!parent) {
                            return null;
                        }
                        for (const child of parent.children) {
                            if (child === node) continue;
                            if (child.textContent && child.textContent.trim().length > 0) {
                                return child.textContent.trim();
                            }
                        }
                        return parent.textContent?.trim() ?? null;
                    }");

                    if (!string.IsNullOrWhiteSpace(sibling))
                    {
                        var siblingValue = ExtractValueFromLabelText(sibling, label);
                        if (!string.IsNullOrWhiteSpace(siblingValue))
                        {
                            return siblingValue;
                        }
                        return sibling.Trim();
                    }
                }
            }
            catch
            {
                // ignored
            }

            return null;
        }

        /// <summary>
        /// Extracts a value by removing the label prefix or suffix.
        /// </summary>
        private static string? ExtractValueFromLabelText(string text, string label)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var cleaned = text.Trim();
            var normalizedLabel = label.Trim();
            var colonIndex = cleaned.IndexOf(':', StringComparison.Ordinal);
            if (colonIndex >= 0 && colonIndex < cleaned.Length - 1)
            {
                return cleaned[(colonIndex + 1)..].Trim();
            }

            if (cleaned.Length > normalizedLabel.Length &&
                cleaned.Contains(normalizedLabel, StringComparison.OrdinalIgnoreCase))
            {
                return cleaned.Replace(normalizedLabel, string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            }

            return null;
        }

        /// <summary>
        /// Attempts to infer the property type from the page content.
        /// </summary>
        private static async Task<string?> TryExtractPropertyTypeAsync(IPage page)
        {
            try
            {
                var fromHeading = await page.EvaluateAsync<string?>(@"() => {
                    const heading = document.querySelector('h1');
                    if (!heading) return null;
                    const parent = heading.parentElement;
                    if (!parent) return null;
                    const paragraph = parent.querySelector('p');
                    return paragraph ? paragraph.textContent?.trim() : null;
                }");

                if (!string.IsNullOrWhiteSpace(fromHeading))
                {
                    return fromHeading;
                }

                var bodyText = await page.InnerTextAsync("body");
                foreach (var type in KnownPropertyTypes)
                {
                    if (bodyText.Contains(type, StringComparison.OrdinalIgnoreCase))
                    {
                        return type;
                    }
                }
            }
            catch
            {
                // ignored
            }

            return null;
        }

        /// <summary>
        /// Parses a price value from free text.
        /// </summary>
        private static decimal ParsePrice(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            var digitsOnly = new string(text.Where(char.IsDigit).ToArray());
            if (decimal.TryParse(digitsOnly, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            return 0;
        }

        /// <summary>
        /// Parses a size value from free text.
        /// </summary>
        private static int ParseSize(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            var digits = new string(text.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, out var value) ? value : 0;
        }

        /// <summary>
        /// Parses a rooms count from free text.
        /// </summary>
        private static int ParseRooms(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return 0;
            }

            var digits = new string(text.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, out var value) ? value : 0;
        }

        /// <summary>
        /// Parses a year value from free text.
        /// </summary>
        private static int? ParseYear(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var digits = new string(text.Where(char.IsDigit).ToArray());
            return int.TryParse(digits, out var value) ? value : null;
        }

        /// <summary>
        /// Extracts a zip code and city name from text.
        /// </summary>
        private static (int? zip, string? city) ExtractZipAndCity(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return (null, null);
            }

            var match = ZipRegex.Match(text);
            if (match.Success && match.Groups["zip"].Success)
            {
                var zip = int.Parse(match.Groups["zip"].Value, CultureInfo.InvariantCulture);
                var city = match.Groups["city"].Success ? match.Groups["city"].Value.Trim() : null;
                return (zip, string.IsNullOrWhiteSpace(city) ? null : city);
            }

            return (null, null);
        }

        /// <summary>
        /// Gets inner text from the first matching locator.
        /// </summary>
        private static async Task<string?> TryGetTextAsync(ILocator locator)
        {
            try
            {
                if (await locator.CountAsync() == 0)
                {
                    return null;
                }
                return (await locator.First.InnerTextAsync(new LocatorInnerTextOptions { Timeout = 1500 })).Trim();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Gets the href attribute from the first matching locator.
        /// </summary>
        private static async Task<string?> TryGetHrefAsync(ILocator locator)
        {
            try
            {
                if (await locator.CountAsync() == 0)
                {
                    return null;
                }

                return await locator.First.GetAttributeAsync("href");
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Extracts image URLs from a search result card.
        /// </summary>
        private async Task<List<string>> ExtractCardImageUrlsAsync(ILocator card)
        {
            var selector = _options.Selectors.CardImageSelector;
            var locator = string.IsNullOrWhiteSpace(selector) ? card.Locator("img") : card.Locator(selector);

            if (await locator.CountAsync() == 0)
            {
                locator = card.Locator("img");
            }

            var images = new List<string>();

            try
            {
                var count = await locator.CountAsync();
                for (var i = 0; i < count; i++)
                {
                    var node = locator.Nth(i);
                    var src = await node.GetAttributeAsync("src");
                    src ??= await node.GetAttributeAsync("data-src");
                    src ??= await node.GetAttributeAsync("data-fallback-src");

                    if (string.IsNullOrWhiteSpace(src))
                    {
                        src = ExtractFirstFromSrcSet(await node.GetAttributeAsync("srcset"));
                    }

                    var normalized = NormalizeCardImageUrl(src);
                    if (string.IsNullOrWhiteSpace(normalized) || !IsLikelyPropertyImageUrl(normalized))
                    {
                        continue;
                    }

                    if (images.Any(existing => string.Equals(existing, normalized, StringComparison.OrdinalIgnoreCase)))
                    {
                        continue;
                    }

                    images.Add(normalized);
                }
            }
            catch
            {
                // ignored
            }

            return images;
        }

        /// <summary>
        /// Extracts image URLs from the page using the selector.
        /// </summary>
        private static async Task<List<string>> ExtractImagesAsync(IPage page, string selector)
        {
            var images = new List<string>();
            var locators = page.Locator(selector);
            var count = await locators.CountAsync();
            for (var i = 0; i < count; i++)
            {
                var src = await locators.Nth(i).GetAttributeAsync("src");
                if (!string.IsNullOrWhiteSpace(src) && !images.Contains(src))
                {
                    images.Add(src);
                }
            }
            return images;
        }

        /// <summary>
        /// Normalizes a card image URL and filters invalid values.
        /// </summary>
        private string? NormalizeCardImageUrl(string? candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                return null;
            }

            if (candidate.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (candidate.StartsWith("//", StringComparison.Ordinal))
            {
                candidate = $"https:{candidate}";
            }

            var normalized = NormalizeUrl(candidate);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return null;
            }

            return normalized.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? normalized
                : null;
        }

        /// <summary>
        /// Extracts the first URL from an image srcset attribute.
        /// </summary>
        private static string? ExtractFirstFromSrcSet(string? srcset)
        {
            if (string.IsNullOrWhiteSpace(srcset))
            {
                return null;
            }

            var firstPart = srcset
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Trim())
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(firstPart))
            {
                return null;
            }

            var urlCandidate = firstPart.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return string.IsNullOrWhiteSpace(urlCandidate) ? null : urlCandidate;
        }

        /// <summary>
        /// Determines whether a URL looks like a property image.
        /// </summary>
        private static bool IsLikelyPropertyImageUrl(string url)
        {
            var lower = url.ToLowerInvariant();
            if (lower.EndsWith(".svg") || lower.EndsWith(".gif"))
            {
                return false;
            }

            return !(lower.Contains("logo") ||
                     lower.Contains("icon") ||
                     lower.Contains("placeholder") ||
                     lower.Contains("realtor_branch") ||
                     lower.Contains("/realtor_") ||
                     lower.Contains("realtor_"));
        }

        /// <summary>
        /// Normalizes a relative or absolute URL against the base URL.
        /// </summary>
        private string? NormalizeUrl(string? href)
        {
            if (string.IsNullOrWhiteSpace(href))
            {
                return null;
            }

            if (Uri.TryCreate(href, UriKind.Absolute, out var absolute))
            {
                return absolute.ToString();
            }

            var baseUrl = _options.BaseUrl.TrimEnd('/');
            var cleaned = href.StartsWith("/", StringComparison.Ordinal) ? href : "/" + href;
            return $"{baseUrl}{cleaned}";
        }

        /// <summary>
        /// Disposes the underlying browser resources.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                await _context.CloseAsync();
            }
            catch
            {
                // ignored
            }
            await _browser.CloseAsync();
            _playwright.Dispose();
            _disposed = true;
        }
        #endregion
    }
}
