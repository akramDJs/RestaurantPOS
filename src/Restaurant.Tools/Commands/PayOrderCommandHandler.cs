using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class PayOrderCommandHandler
    {
        private readonly RestaurantContext _db;

        public PayOrderCommandHandler(RestaurantContext db) => _db = db;

        // args: ["pay-order", "<orderId>", "<method>", optional "<terminalId>"]
        public async Task ExecuteAsync(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("Usage: pay-order <orderId> <method> [terminalId]");
                return;
            }

            if (!int.TryParse(args[1], out int orderId))
            {
                Console.WriteLine("Invalid orderId.");
                return;
            }

            string method = args[2];
            int? terminalId = null;
            if (args.Length >= 4 && int.TryParse(args[3], out int tId)) terminalId = tId;

            var order = await _db.Commandes
                .Include(o => o.CommandeDetails)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                Console.WriteLine("Commande introuvable.");
                return;
            }

            var details = order.CommandeDetails ?? new System.Collections.Generic.List<CommandeDetail>();
            decimal total = details.Sum(d => d.PrixUnitaire * d.Quantite);

            var payment = new Paiement
            {
                CommandeId = order.Id,
                Date = DateTime.UtcNow,
                Methode = method,
                Montant = total,
                TerminalId = terminalId
            };

            await _db.Paiements.AddAsync(payment);

            order.Statut = "paid";

            await _db.SaveChangesAsync();

            Console.WriteLine($"Payment recorded. Order {order.Id} paid {total:N2} via {method}.");
            Console.WriteLine($"Order {order.Id} status set to 'paid'.");

            Console.WriteLine("---- TICKET ----");
            Console.WriteLine($"Order: {order.Id}  Table: {order.TableRestaurantId}  Cashier: {order.UtilisateurId}");

            foreach (var d in details)
            {
                var product = await _db.Produits.FindAsync(d.ProduitId);
                Console.WriteLine($"{product?.Nom} x{d.Quantite} @ {d.PrixUnitaire:N2} = {(d.PrixUnitaire * d.Quantite):N2}");
            }

            Console.WriteLine($"TOTAL: {total:N2}");
            Console.WriteLine("---- END TICKET ----");
        }
    }
}
