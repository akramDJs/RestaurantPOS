using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class EnqueueOrderPrintCommandHandler
    {
        private readonly RestaurantContext _db;

        public EnqueueOrderPrintCommandHandler(RestaurantContext db) => _db = db;

        // usage: enqueue-order-print <orderId>
        public async Task ExecuteAsync(int orderId)
        {
            var order = await _db.Commandes
                .Include(o => o.CommandeDetails).ThenInclude(d => d.Produit)
                .Include(o => o.Utilisateur)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                Console.WriteLine("Order not found.");
                return;
            }

            // Build items text
            var itemsBuilder = new StringBuilder();
            foreach (var d in order.CommandeDetails)
            {
                itemsBuilder.AppendLine($"{d.Produit?.Nom} x{d.Quantite}");
            }
            var itemsText = itemsBuilder.ToString().TrimEnd();

            // Load routing rules
            var routes = await _db.PrinterRoutes.Include(r => r.Printer).ToListAsync();

            // printerId -> payload
            var byPrinter = new System.Collections.Generic.Dictionary<int, string>();

            foreach (var d in order.CommandeDetails)
            {
                Printer? target = null;

                // 1. Product rule (highest priority)
                var pr = routes.Where(r => r.IsProductRule && r.ProductId == d.ProduitId)
                               .OrderByDescending(r => r.Priority)
                               .FirstOrDefault();
                if (pr != null) target = pr.Printer;

                // 2. Category rule
                if (target == null && d.Produit?.CategoryId != null)
                {
                    var cr = routes.Where(r => !r.IsProductRule && r.CategoryId == d.Produit.CategoryId)
                                   .OrderByDescending(r => r.Priority)
                                   .FirstOrDefault();
                    if (cr != null) target = cr.Printer;
                }

                // 3. Fallback → first enabled printer
                if (target == null)
                {
                    target = await _db.Printers.FirstOrDefaultAsync(p => p.Enabled);
                    if (target == null) continue;
                }

                // Ensure unique printer
                if (!byPrinter.ContainsKey(target.Id))
                {
                    // Use printer’s custom template or fallback
                    var template = target.Template ?? "Order #{orderId}\n{items}\nServer: {user}";

                    var payload = template
                        .Replace("{orderId}", order.Id.ToString())
                        .Replace("{items}", itemsText)
                        .Replace("{user}", order.Utilisateur?.Nom ?? "")
                        .Replace("{date}", DateTime.Now.ToString("g"));

                    byPrinter[target.Id] = payload;
                }
            }

            // Save jobs
            foreach (var kv in byPrinter)
            {
                var printerId = kv.Key;
                var payload = kv.Value;
                var uniqueKey = $"order:{order.Id}:printer:{printerId}";

                var exists = await _db.PrintJobs.AnyAsync(p => p.UniqueKey == uniqueKey && p.Status != "failed");
                if (exists) continue;

                var job = new PrintJob
                {
                    PrinterId = printerId,
                    CommandeId = order.Id,
                    Payload = payload,
                    Priority = 100,
                    Status = "queued",
                    Attempts = 0,
                    CreatedAt = DateTime.UtcNow,
                    UniqueKey = uniqueKey
                };

                await _db.PrintJobs.AddAsync(job);
            }

            await _db.SaveChangesAsync();
            Console.WriteLine($"Enqueued print jobs for order {order.Id} -> {byPrinter.Count} printers.");
        }
    }
}
