using BoligLibary;
using BoligLibary.Database;
using Microsoft.EntityFrameworkCore;

namespace BoligLibary
{
    /// <summary>
    /// Provides data access operations for users.
    /// </summary>
    public class UserRepository
    {
        #region Instance fields
        private readonly BoligMatchDbContext _context;
        #endregion

        #region Constructor
        /// <summary>
        /// Creates a repository using the provided database context.
        /// </summary>
        public UserRepository(BoligMatchDbContext context)
        {
            _context = context;
        }
        #endregion

        #region Methods

      
       

        /// <summary>
        /// Adds a new user after validating the input.
        /// </summary>
        public User? Add(User user)
        {
            user.Validate();
            if (_context.Users.Any(u => u.Email == user.Email))
            {
                throw new ArgumentException("Email is already in use", nameof(user.Email));
            }
            if (_context.Users.Any(u => u.Username == user.Username))
            {
                throw new ArgumentException("Username is already in use", nameof(user.Username));
            }
            _context.Users.Add(user);
            _context.SaveChanges();
            return user;
        }

        /// <summary>
        /// Retrieves all users.
        /// </summary>
        public List<User> GetAll()
        {
            return _context.Users.ToList();
        }

        /// <summary>
        /// Retrieves a user by identifier.
        /// </summary>
        public User? GetById(int id)
        {
            return _context.Users.FirstOrDefault(u => u.Id == id);
        }

        /// <summary>
        /// Updates an existing user after validating the input.
        /// </summary>
        public User? Update(User user)
        {
            user.Validate();
            var existingUser = _context.Users.FirstOrDefault(u => u.Id == user.Id);
            if (existingUser == null)
            {
                return null;
            }
            existingUser.Username = user.Username;
            existingUser.Email = user.Email;
            existingUser.PasswordHash = user.PasswordHash;
            existingUser.Income1 = user.Income1;
            existingUser.Income2 = user.Income2;
            existingUser.Savings = user.Savings;
            existingUser.Debt1 = user.Debt1;
            existingUser.Debt2 = user.Debt2;
            existingUser.MaxDebtFactor = user.MaxDebtFactor;
            existingUser.MinPriceSetting = user.MinPriceSetting;
            existingUser.MaxPriceSetting = user.MaxPriceSetting;
            existingUser.MinM2 = user.MinM2;
            existingUser.PreferredZipCodes = user.PreferredZipCodes;
            _context.SaveChanges();
            return existingUser;
        }
        #endregion
    }
}
