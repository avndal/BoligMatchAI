using BoligLibary.Database;
using Microsoft.EntityFrameworkCore;

namespace BoligLibary
{
    /// <summary>
    /// Provides data access operations for properties.
    /// </summary>
    public class PropertyRepository
    {
        #region Instance fields
        private readonly BoligMatchDbContext _context;
        #endregion

        #region Constructor
        /// <summary>
        /// Creates a repository using the provided database context.
        /// </summary>
        public PropertyRepository(BoligMatchDbContext context)
        {
            _context = context;
        }
        #endregion

        #region Methods
        /// <summary>
        /// Saves a property to the database if it doesn't already exist (based on URL).
        /// If a property with the same URL exists, it is ignored.
        /// </summary>
        public async Task<PropertyListingData?> SaveOrIgnoreAsync(PropertyListingData property)
        {
            if (property == null)
            {
                return null;
            }

            // Check if property with this URL already exists
            if (!string.IsNullOrWhiteSpace(property.Url))
            {
                var existing = await _context.Properties
                    .FirstOrDefaultAsync(p => p.Url == property.Url);

                if (existing != null)
                {
                    // Duplicate found, ignore it
                    return null;
                }
            }

            // Set CreatedAt if not already set
            if (property.CreatedAt == default)
            {
                property.CreatedAt = DateTime.UtcNow;
            }

            _context.Properties.Add(property);
            await _context.SaveChangesAsync();
            return property;
        }

        /// <summary>
        /// Saves multiple properties to the database, ignoring duplicates (based on URL).
        /// </summary>
        public async Task<int> SaveOrIgnoreBatchAsync(List<PropertyListingData> properties)
        {
            if (properties == null || properties.Count == 0)
            {
                return 0;
            }

            // Filter out null entries and entries without URLs
            var validProperties = properties
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Url))
                .ToList();

            if (validProperties.Count == 0)
            {
                return 0;
            }

            // Get all existing URLs in one query
            var existingUrls = await _context.Properties
                .Where(p => p.Url != null)
                .Select(p => p.Url!)
                .ToListAsync();

            var existingUrlSet = new HashSet<string>(existingUrls, StringComparer.OrdinalIgnoreCase);

            // Filter out duplicates
            var newProperties = validProperties
                .Where(p => !existingUrlSet.Contains(p.Url!))
                .ToList();

            if (newProperties.Count == 0)
            {
                return 0;
            }

            // Set CreatedAt for all new properties
            var now = DateTime.UtcNow;
            foreach (var property in newProperties)
            {
                if (property.CreatedAt == default)
                {
                    property.CreatedAt = now;
                }
            }

            _context.Properties.AddRange(newProperties);
            await _context.SaveChangesAsync();
            return newProperties.Count;
        }

        /// <summary>
        /// Retrieves all properties from the database.
        /// </summary>
        public List<PropertyListingData> GetAll()
        {
            return _context.Properties.ToList();
        }

        /// <summary>
        /// Retrieves a property by its URL.
        /// </summary>
        public PropertyListingData? GetByUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            return _context.Properties
                .FirstOrDefault(p => p.Url == url);
        }

        /// <summary>
        /// Retrieves a property by its URL asynchronously.
        /// </summary>
        public async Task<PropertyListingData?> GetByUrlAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            return await _context.Properties
                .FirstOrDefaultAsync(p => p.Url == url);
        }
        #endregion
    }
}
