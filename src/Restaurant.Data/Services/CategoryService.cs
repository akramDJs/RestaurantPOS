using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Data.Services
{
    public class CategoryService
    {
        private readonly RestaurantContext _context;
        public CategoryService(RestaurantContext context) => _context = context;

        public async Task<List<Category>> GetAllAsync()
            => await _context.Categories.ToListAsync();

        public async Task<Category?> GetByIdAsync(int id)
            => await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

        public async Task<Category> AddAsync(string nom, string? description = null)
        {
            var cat = new Category { Nom = nom, Description = description };
            _context.Categories.Add(cat);
            await _context.SaveChangesAsync();
            return cat;
        }

        public async Task<bool> UpdateAsync(int id, string nom, string? description)
        {
            var cat = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (cat == null) return false;
            cat.Nom = nom;
            cat.Description = description;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var cat = await _context.Categories
                .Include(c => c.Produits)
                .FirstOrDefaultAsync(c => c.Id == id);
            if (cat == null) return false;

            if (cat.Produits != null && cat.Produits.Any())
            {
                // Prevent deletion if products exist. Change this behavior if you want auto-reassign.
                return false;
            }

            _context.Categories.Remove(cat);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
