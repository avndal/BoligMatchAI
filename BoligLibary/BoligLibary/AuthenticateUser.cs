using BoligLibary.Database;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BoligLibary
{
    /// <summary>
    /// Provides user authentication against the configured database context.
    /// </summary>
    public class AuthenticateUser
    {
        private readonly BoligMatchDbContext _context;

        /// <summary>
        /// Creates an authenticator that uses the provided database context.
        /// </summary>
        public AuthenticateUser(BoligMatchDbContext context)
        {
            _context = context;
        }


        /// <summary>
        /// Authenticates a user by username and password.
        /// </summary>
        public bool? AuthUser(string userName, string password)
        {
            var user = _context.Users.FirstOrDefault(u => u.Username == userName);
            if (user == null)
            {
                return false; // User not found
            }
            // Verify the plain text password against Argon2 hash
            return PasswordHasher.VerifyPassword(password, user.PasswordHash);
        }
    }

        // Argon2 password hashing
        /// <summary>
        /// Provides Argon2id password hashing and verification helpers.
        /// </summary>
        public static class PasswordHasher
        {
            /// <summary>
            /// Hashes the provided password using Argon2id and returns a value in the format: "salt:hash" (Base64).
            /// </summary>
            public static string HashPassword(string password)
            {
                // Generate random salt
                byte[] salt = new byte[16];
                using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
                {
                    rng.GetBytes(salt);
                }

                var argon2 = new Konscious.Security.Cryptography.Argon2id(Encoding.UTF8.GetBytes(password))
                {
                    Salt = salt,
                    DegreeOfParallelism = 8,
                    Iterations = 4,
                    MemorySize = 65536
                };

                byte[] hash = argon2.GetBytes(32);
                // Save salt and hash as base64: salt:hash
                return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
            }

            /// <summary>
            /// Verifies a password against a stored "salt:hash" (Base64) value created by <see cref="HashPassword"/>.
            /// </summary>
            public static bool VerifyPassword(string password, string stored)
            {
                var parts = stored.Split(':');
                if (parts.Length != 2) return false;

                byte[] salt = Convert.FromBase64String(parts[0]);
                byte[] hash = Convert.FromBase64String(parts[1]);

                var argon2 = new Konscious.Security.Cryptography.Argon2id(Encoding.UTF8.GetBytes(password))
                {
                    Salt = salt,
                    DegreeOfParallelism = 8,
                    Iterations = 4,
                    MemorySize = 65536
                };

                byte[] computedHash = argon2.GetBytes(32);
                return hash.SequenceEqual(computedHash);
            }

        }
}

