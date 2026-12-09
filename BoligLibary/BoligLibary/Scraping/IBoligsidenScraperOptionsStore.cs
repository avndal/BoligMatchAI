using System;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Provides runtime storage for Boligsiden scraper configuration.
    /// </summary>
    public interface IBoligsidenScraperOptionsStore
    {
        /// <summary>
        /// Gets a snapshot of the current options.
        /// </summary>
        BoligsidenScraperOptions Get();

        /// <summary>
        /// Replaces the current options and returns the stored snapshot.
        /// </summary>
        BoligsidenScraperOptions Set(BoligsidenScraperOptions options);

        /// <summary>
        /// Updates the current options atomically and returns the stored snapshot.
        /// </summary>
        BoligsidenScraperOptions Update(Action<BoligsidenScraperOptions> update);

        /// <summary>
        /// Resets options back to default values and returns the stored snapshot.
        /// </summary>
        BoligsidenScraperOptions Reset();
    }
}
