using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data.Entities;

namespace Restaurant.Data.Services
{
    public class CaissierService
    {
        private readonly RestaurantContext _db;

        public CaissierService(RestaurantContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Validate an order: compute the total, create a Paiement, decrement stock, save and return the Paiement.
        /// This version DOES NOT assign to a read-only Commande.Total property (avoids compile error).
        /// </summary>
        public async Task<Paiement> ValiderCommandeAsync(int commandeId, string methode)
        {
            // load order with details and related products
            var commande = await _db.Commandes
                .Include(c => c.CommandeDetails!).ThenInclude(d => d.Produit)
                .FirstOrDefaultAsync(c => c.Id == commandeId);

            if (commande == null)
                throw new InvalidOperationException("Commande introuvable.");

            // compute total from details using produit.Prix (safe if CommandeDetail doesn't have Prix)
            decimal total = 0m;
            if (commande.CommandeDetails != null)
            {
                foreach (var d in commande.CommandeDetails)
                {
                    var unitPrice = d.Produit?.Prix ?? 0m;   // use product price
                    total += unitPrice * d.Quantite;
                }
            }

            // create payment
            var paiement = new Paiement
            {
                CommandeId = commande.Id,
                Montant = total,
                Methode = string.IsNullOrWhiteSpace(methode) ? "espece" : methode,
                Date = DateTime.Now
            };

            _db.Paiements.Add(paiement);

            // decrement stock
            if (commande.CommandeDetails != null)
            {
                foreach (var d in commande.CommandeDetails)
                {
                    if (d.Produit == null) continue;
                    d.Produit.Stock = Math.Max(0, d.Produit.Stock - d.Quantite);
                }
            }

            await _db.SaveChangesAsync();
            return paiement;
        }
    }
}
