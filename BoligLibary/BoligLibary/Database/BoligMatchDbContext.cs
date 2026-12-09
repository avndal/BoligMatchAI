using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace BoligLibary.Database
{
    /// <summary>
    /// Entity Framework database context for the application.
    /// </summary>
    public class BoligMatchDbContext : DbContext
    {
        #region Constructor
        /// <summary>
        /// Creates a new database context with the provided options.
        /// </summary>
        public BoligMatchDbContext(DbContextOptions<BoligMatchDbContext> options) : base(options) { }
        #endregion
      
        #region Properties
        /// <summary>
        /// Gets or sets the users table.
        /// </summary>
        public DbSet<User> Users { get; set; }

        /// <summary>
        /// Gets or sets the properties table.
        /// </summary>
        public DbSet<PropertyListingData> Properties { get; set; }
        #endregion

        #region Methods
        /// <summary>
        /// Configures the model for the database context.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure PropertyListingData entity
            modelBuilder.Entity<PropertyListingData>(entity =>
            {
                // Configure ImageUrls as JSON column with value comparer
                entity.Property(e => e.ImageUrls)
                    .HasConversion(
                        v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                        v => string.IsNullOrWhiteSpace(v) 
                            ? new List<string>() 
                            : System.Text.Json.JsonSerializer.Deserialize<List<string>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<string>())
                    .HasColumnType("nvarchar(max)")
                    .Metadata.SetValueComparer(new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<string>>(
                        (c1, c2) => c1!.SequenceEqual(c2!),
                        c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                        c => c.ToList()));

                // Configure decimal properties with proper precision
                entity.Property(e => e.Price)
                    .HasPrecision(18, 2);

                entity.Property(e => e.OwnerExpenses)
                    .HasPrecision(18, 2);

                entity.Property(e => e.PricePerSquareMeter)
                    .HasPrecision(18, 2);

                // Create unique index on Url for duplicate checking
                entity.HasIndex(e => e.Url)
                    .IsUnique()
                    .HasFilter("[Url] IS NOT NULL");

                // Set default value for CreatedAt
                entity.Property(e => e.CreatedAt)
                    .HasDefaultValueSql("GETUTCDATE()");
            });
        }
        #endregion
    }
}
