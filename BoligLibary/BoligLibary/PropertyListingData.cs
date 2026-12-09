using System;
using System.Collections.Generic;

namespace BoligLibary
{
    /// <summary>
    /// Represents a property listing with parsed summary and detail fields.
    /// </summary>
    public class PropertyListingData
    {
        #region Properties
        /// <summary>
        /// Gets or sets the database identifier for the listing.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the provider listing identifier, if known.
        /// </summary>
        public string? ListingId { get; set; } // Bliver ikke brugt lige nu

        /// <summary>
        /// Gets or sets the street address.
        /// </summary>
        public string? Address { get; set; }

        /// <summary>
        /// Gets or sets the city name.
        /// </summary>
        public string? City { get; set; }

        /// <summary>
        /// Gets or sets the zip code.
        /// </summary>
        public int ZipCode { get; set; }

        /// <summary>
        /// Gets or sets the municipality name, if known.
        /// </summary>
        public string? Municipality { get; set; } // Bliver ikke brugt lige nu

        /// <summary>
        /// Gets or sets the property type.
        /// </summary>
        public string? PropertyType { get; set; } // Henter ikke PropertyType rigtigt, den henter Address istedet

        /// <summary>
        /// Gets or sets the energy label.
        /// </summary>
        public string? EnergyLabel { get; set; } // henter ikke EnergyLabel rigtigt

        /// <summary>
        /// Gets or sets the listing price.
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Gets or sets the price per square meter, when available.
        /// </summary>
        public decimal? PricePerSquareMeter { get; set; }

        /// <summary>
        /// Gets or sets the living area size in square meters.
        /// </summary>
        public int Size { get; set; }

        /// <summary>
        /// Gets or sets the number of rooms.
        /// </summary>
        public int NumberOfRooms { get; set; }

        /// <summary>
        /// Gets or sets the owner expenses amount.
        /// </summary>
        public decimal OwnerExpenses { get; set; }

        /// <summary>
        /// Gets or sets the listing URL.
        /// </summary>
        public string? Url { get; set; }

        /// <summary>
        /// Gets or sets the realtor name.
        /// </summary>
        public string? RealtorName { get; set; } // den henter altid null lige nu

        /// <summary>
        /// Gets or sets the year the property was built.
        /// </summary>
        public int? YearBuilt { get; set; }

        /// <summary>
        /// Gets or sets the listing description.
        /// </summary>
        public string? Description { get; set; } // den henter altid null lige nu

        /// <summary>
        /// Gets or sets the image URLs for the listing.
        /// </summary>
        public List<string> ImageUrls { get; set; } = new();

        /// <summary>
        /// Gets or sets the creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        #endregion
    }
}
