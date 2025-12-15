using System.Linq;
using Restaurant.Data;
using Restaurant.Data.Entities;
using Restaurant.Data.Utils;

namespace Restaurant.Data.Services
{
    public class AuthService
    {
        private readonly RestaurantContext _context;

        public AuthService(RestaurantContext context)
        {
            _context = context;
        }

        public Utilisateur? Login(string username, string password)
        {
            var user = _context.Utilisateurs.SingleOrDefault(u => u.Nom == username);
            if (user == null) return null;

            string hashed = PasswordHelper.HashPassword(password);

            return user.MotDePasse == hashed ? user : null;
        }

        public bool Register(string username, string password, string role)
        {
            // Check if username already exists
            if (_context.Utilisateurs.Any(u => u.Nom == username))
                return false;

            var newUser = new Utilisateur
            {
                Nom = username,
                MotDePasse = PasswordHelper.HashPassword(password),
                Role = role,
                CreatedAt = DateTime.Now
            };

            _context.Utilisateurs.Add(newUser);
            _context.SaveChanges();
            return true;
        }
    }
}
