using BoligLibary;
using BoligLibary.Scraping;
using Microsoft.AspNetCore.Mvc;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace BoligAPI.Controllers
{
    [ApiController]
    [Route("api/properties")]
    public class PropertiesController : ControllerBase
    {
        private readonly IBoligsidenScraperOptionsStore _optionsStore;
        private readonly PropertyRepository _propertyRepository;

        public PropertiesController(IBoligsidenScraperOptionsStore optionsStore, PropertyRepository propertyRepository)
        {
            _optionsStore = optionsStore ?? throw new ArgumentNullException(nameof(optionsStore));
            _propertyRepository = propertyRepository ?? throw new ArgumentNullException(nameof(propertyRepository));
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string location, [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice)
        {
            await using var scraper = await CreateScraperAsync();
            var filters = new PropertySearchFilters
            {
                Location = location,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            };

            var result = await scraper.ScrapeSearchResultsAsync(filters);
            
            // Automatically save all scraped listings to database (duplicates are ignored)
            if (result.Listings != null && result.Listings.Count > 0)
            {
                var listingsList = result.Listings.ToList();
                await _propertyRepository.SaveOrIgnoreBatchAsync(listingsList);
            }

            return Ok(result.Listings);
        }

        [HttpGet("detail")]
        public async Task<IActionResult> Detail([FromQuery] string url)
        {
            await using var scraper = await CreateScraperAsync();
            var detail = await scraper.ScrapePropertyDetailsAsync(url);
            if (detail == null) return NotFound();
            
            // Automatically save scraped detail to database (duplicates are ignored)
            await _propertyRepository.SaveOrIgnoreAsync(detail);

            return Ok(detail);
        }

        private Task<BoligsidenScraper> CreateScraperAsync()
        {
            // Fresh scraper per request to mimic API restart behavior.
            return BoligsidenScraper.CreateAsync(_optionsStore.Get());
        }
    }
}
