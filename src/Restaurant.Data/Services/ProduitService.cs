using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Data.Services
{
    public class ProduitService
    {
        private readonly RestaurantContext _context;

        public ProduitService(RestaurantContext context) => _context = context;

        public async Task<List<Produit>> GetAllAsync()
        {
            return await _context.Produits.Include(p => p.Category).ToListAsync();
        }

        public async Task<Produit?> GetByIdAsync(int id)
        {
            return await _context.Produits.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Produit> AddAsync(string nom, decimal prix, int categoryId, int stock = 0, bool disponible = true)
        {
            var cat = await _context.Categories.FindAsync(categoryId);
            if (cat == null) throw new ArgumentException($"Category ID {categoryId} not found.");

            var produit = new Produit
            {
                Nom = nom,
                Prix = prix,
                CategoryId = categoryId,
                Stock = stock,
                Disponible = disponible
            };

            _context.Produits.Add(produit);
            await _context.SaveChangesAsync();
            return produit;
        }

        public async Task<bool> UpdateAsync(int id, string nom, decimal prix, int categoryId, int stock, bool disponible)
        {
            var produit = await _context.Produits.FirstOrDefaultAsync(p => p.Id == id);
            if (produit == null) return false;

            var cat = await _context.Categories.FindAsync(categoryId);
            if (cat == null) throw new ArgumentException($"Category ID {categoryId} not found.");

            produit.Nom = nom;
            produit.Prix = prix;
            produit.CategoryId = categoryId;
            produit.Stock = stock;
            produit.Disponible = disponible;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var produit = await _context.Produits.FirstOrDefaultAsync(p => p.Id == id);
            if (produit == null) return false;

            _context.Produits.Remove(produit);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
