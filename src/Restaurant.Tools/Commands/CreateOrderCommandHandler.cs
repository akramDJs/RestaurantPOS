using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class CreateOrderCommandHandler
    {
        private readonly RestaurantContext _db;

        public CreateOrderCommandHandler(RestaurantContext db) => _db = db;

        // args: ["create-order", "<userId>", "<tableNumber>", "<itemsToken>"]
        // itemsToken: "3:1,4:2"  (productId:qty comma separated) OR previously separate args will be collapsed by Program
        public async Task ExecuteAsync(string[] args)
        {
            if (args.Length < 4)
            {
                Console.WriteLine("Usage: create-order <userId> <tableNumber> <productId:quantity,...>");
                return;
            }

            if (!int.TryParse(args[1], out int userId) || !int.TryParse(args[2], out int tableNumber))
            {
                Console.WriteLine("Invalid userId or tableNumber.");
                return;
            }

            var itemsToken = args[3];
            var itemParts = itemsToken
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .ToArray();

            var user = await _db.Utilisateurs.FindAsync(userId);
            var table = await _db.TablesRestaurant.FirstOrDefaultAsync(t => t.Numero == tableNumber);
            if (user == null || table == null)
            {
                Console.WriteLine("Utilisateur ou table introuvable.");
                return;
            }

            var commande = new Commande
            {
                UtilisateurId = user.Id,
                TableRestaurantId = table.Id,
                DateCommande = DateTime.UtcNow,
                Statut = "pending",
                CreatedAt = DateTime.UtcNow
            };

            _db.Commandes.Add(commande);
            await _db.SaveChangesAsync(); // get ID

            decimal total = 0m;

            foreach (var item in itemParts)
            {
                var parts = item.Split(':');
                if (parts.Length != 2) continue;

                if (!int.TryParse(parts[0], out int productId) || !int.TryParse(parts[1], out int qty)) continue;

                var product = await _db.Produits.FindAsync(productId);
                if (product == null) continue;

                var detail = new CommandeDetail
                {
                    CommandeId = commande.Id,
                    ProduitId = product.Id,
                    Quantite = qty,
                    PrixUnitaire = product.Prix
                };

                _db.CommandeDetails.Add(detail);
                total += product.Prix * qty;
            }

            await _db.SaveChangesAsync();

            Console.WriteLine($"Order created successfully. ID: {commande.Id}, Total: {total:N2}");
        }
    }
}
