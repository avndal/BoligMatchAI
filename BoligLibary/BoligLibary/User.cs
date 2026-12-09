using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Net.Mail;

namespace BoligLibary
{
    /// <summary>
    /// Represents a user profile and validation rules.
    /// </summary>
    public class User
    {
        #region Properties
        /// <summary>
        /// Gets or sets the user identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the username.
        /// </summary>
        public string Username { get; set; }

        /// <summary>
        /// Gets or sets the user email address.
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the stored password hash.
        /// </summary>
        public string PasswordHash { get; set; }

        /// <summary>
        /// Gets or sets the primary income value.
        /// </summary>
        public int Income1 { get; set; }

        /// <summary>
        /// Gets or sets the secondary income value.
        /// </summary>
        public int? Income2 { get; set; }

        /// <summary>
        /// Gets or sets the savings amount.
        /// </summary>
        public int Savings { get; set; }

        /// <summary>
        /// Gets or sets the primary debt value.
        /// </summary>
        public int Debt1 { get; set; }

        /// <summary>
        /// Gets or sets the secondary debt value.
        /// </summary>
        public int? Debt2{ get; set; }

        /// <summary>
        /// Gets or sets the maximum debt factor.
        /// </summary>
        public double MaxDebtFactor { get; set; }

        /// <summary>
        /// Gets or sets the minimum price preference.
        /// </summary>
        public int MinPriceSetting { get; set; }

        /// <summary>
        /// Gets or sets the maximum price preference.
        /// </summary>
        public int MaxPriceSetting { get; set; }

        /// <summary>
        /// Gets or sets the minimum square meters preference.
        /// </summary>
        public int MinM2 { get; set; }

        /// <summary>
        /// Gets or sets the preferred zip codes as a string.
        /// </summary>
        public string PreferredZipCodes { get; set; }

        /// <summary>
        /// Gets or sets the creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        #endregion




        #region Methods
        /// <summary>
        /// Validates the username.
        /// </summary>
        public void ValidateName()
        {
            if (Username == null)
            {
                throw new ArgumentNullException(nameof(Username), "Name cannot be null");
            }
            if (Username.Length <= 2)
            {
                throw new ArgumentOutOfRangeException("Name must be at least 2 characters long", nameof(Username));
            }

        }

        /// <summary>
        /// Validates the email address.
        /// </summary>
        public void ValidateEmail()
        {
            if (string.IsNullOrEmpty(Email))
            {
                throw new ArgumentNullException(nameof(Email), "Email is required");
            }

            try
            {
                var addr = new MailAddress(Email);
                if (addr.Address != Email)
                {
                    throw new ArgumentException("Email is not valid!");
                }
            }
            catch
            {
                throw new ArgumentException("Email is not valid!");
            }
        }

        /// <summary>
        /// Validates the password rules.
        /// </summary>
        public void ValidatePassword()
        {
            if (string.IsNullOrEmpty(PasswordHash))
            {
                throw new ArgumentNullException(nameof(PasswordHash), "Password is required");
            }
            if (PasswordHash.Length < 8)
            {
                throw new ArgumentException("Password must be at least 8 characters long", nameof(PasswordHash));
            }
            var hasUpperCase = new Regex(@"[A-Z]+");
            var hasLowerCase = new Regex(@"[a-z]+");
            var hasDigit = new Regex(@"\d+");
            if (!hasUpperCase.IsMatch(PasswordHash))
            {
                throw new ArgumentException("Password must contain at least one uppercase letter", nameof(PasswordHash));
            }
            if (!hasLowerCase.IsMatch(PasswordHash))
            {
                throw new ArgumentException("Password must contain at least one lowercase letter", nameof(PasswordHash));
            }
            if (!hasDigit.IsMatch(PasswordHash))
            {
                throw new ArgumentException("Password must contain at least one digit", nameof(PasswordHash));
            }
        }

        /// <summary>
        /// Runs all validation checks for the user.
        /// </summary>
        public void Validate()
        {
            ValidateName();
            ValidateEmail();
            ValidatePassword();
        }
        #endregion
    }

}

/// <summary>
/// Represents a simple login request payload containing credentials.
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// Gets or sets the username of the user attempting to log in.
    /// </summary>
    public string? Username { get; set; }

    /// <summary>
    /// Gets or sets the plain text password of the user attempting to log in.
    /// </summary>
    public string? Password { get; set; }

}
