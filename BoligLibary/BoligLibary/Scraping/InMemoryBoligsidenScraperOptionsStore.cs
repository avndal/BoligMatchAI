using System;

namespace BoligLibary.Scraping
{
    /// <summary>
    /// Thread-safe in-memory store for Boligsiden scraper options.
    /// </summary>
    public sealed class InMemoryBoligsidenScraperOptionsStore : IBoligsidenScraperOptionsStore
    {
        #region Instance fields
        private readonly object _sync = new();
        private BoligsidenScraperOptions _options;
        #endregion

        #region Constructor
        /// <summary>
        /// Creates an in-memory options store with the given initial options.
        /// </summary>
        public InMemoryBoligsidenScraperOptionsStore(BoligsidenScraperOptions? initialOptions = null)
        {
            _options = (initialOptions ?? new BoligsidenScraperOptions()).Clone();
        }
        #endregion

        #region Methods
        /// <inheritdoc />
        public BoligsidenScraperOptions Get()
        {
            lock (_sync)
            {
                return _options.Clone();
            }
        }

        /// <inheritdoc />
        public BoligsidenScraperOptions Set(BoligsidenScraperOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            lock (_sync)
            {
                _options = options.Clone();
                return _options.Clone();
            }
        }

        /// <inheritdoc />
        public BoligsidenScraperOptions Update(Action<BoligsidenScraperOptions> update)
        {
            if (update == null)
            {
                throw new ArgumentNullException(nameof(update));
            }

            lock (_sync)
            {
                var workingCopy = _options.Clone();
                update(workingCopy);
                _options = workingCopy;
                return _options.Clone();
            }
        }

        /// <inheritdoc />
        public BoligsidenScraperOptions Reset()
        {
            lock (_sync)
            {
                _options = new BoligsidenScraperOptions();
                return _options.Clone();
            }
        }
        #endregion
    }
}
