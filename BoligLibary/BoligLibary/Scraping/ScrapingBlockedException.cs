using System;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Exception raised when scraping is blocked by a remote protection layer.
    /// </summary>
    public sealed class ScrapingBlockedException : Exception
    {
        #region Constructor
        /// <summary>
        /// Creates a new blocked scraping exception with optional context details.
        /// </summary>
        public ScrapingBlockedException(string message, string? url = null, string? blocker = null, Exception? innerException = null)
            : base(message, innerException)
        {
            Url = url;
            Blocker = blocker;
        }
        #endregion

        #region Properties
        /// <summary>
        /// Gets the URL that triggered the block, if available.
        /// </summary>
        public string? Url { get; }

        /// <summary>
        /// Gets the blocking mechanism name, if available.
        /// </summary>
        public string? Blocker { get; }
        #endregion
    }
}
