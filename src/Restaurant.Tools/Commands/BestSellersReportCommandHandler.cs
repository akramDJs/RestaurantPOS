using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class BestSellersReportCommandHandler
    {
        private readonly RestaurantContext _db;

        public BestSellersReportCommandHandler(RestaurantContext db) => _db = db;

        // Usage examples:
        // best-sellers                        -> last calendar month (default)
        // best-sellers month --top 10
        // best-sellers week --category 2
        // best-sellers range 2025-08-01 2025-08-31 --top 20
        public async Task ExecuteAsync(string[] args)
        {
            // Defaults
            DateTime utcNow = DateTime.UtcNow;
            DateTime start, end;
            int? categoryId = null;
            int top = 50;

            // Parse "period" (args[1]) and named options
            string period = args.Length >= 2 && !args[1].StartsWith("--") ? args[1].ToLowerInvariant() : "month";

            // helper to parse named options (--category, --top)
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--category" && i + 1 < args.Length && int.TryParse(args[i + 1], out var cid))
                {
                    categoryId = cid;
                    i++;
                }
                else if (args[i] == "--top" && i + 1 < args.Length && int.TryParse(args[i + 1], out var t))
                {
                    top = t;
                    i++;
                }
            }

            if (period == "month")
            {
                // previous calendar month
                var firstOfThisMonth = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                start = firstOfThisMonth.AddMonths(-1);
                end = firstOfThisMonth.AddTicks(-1);
            }
            else if (period == "week")
            {
                // last 7 days (including today)
                start = utcNow.Date.AddDays(-6);
                end = utcNow;
            }
            else if (period == "day")
            {
                start = utcNow.Date;
                end = utcNow;
            }
            else if (period == "all")
            {
                start = DateTime.MinValue;
                end = DateTime.MaxValue;
            }
            else if (period == "range")
            {
                // require args[2] and args[3] as yyyy-MM-dd
                if (args.Length < 4 || !DateTime.TryParse(args[2], out var s) || !DateTime.TryParse(args[3], out var e))
                {
                    Console.WriteLine("Usage: best-sellers range <yyyy-MM-dd> <yyyy-MM-dd> [--category <id>] [--top <n>]");
                    return;
                }
                start = new DateTime(s.Year, s.Month, s.Day, 0, 0, 0, DateTimeKind.Utc);
                end = new DateTime(e.Year, e.Month, e.Day, 23, 59, 59, DateTimeKind.Utc);
            }
            else
            {
                // maybe a date token was passed directly (yyyy-MM-dd) or unknown -> fallback to month
                if (args.Length >= 3 && DateTime.TryParse(args[1], out var tryDate))
                {
                    start = tryDate.Date;
                    end = tryDate.Date.AddDays(1).AddTicks(-1);
                }
                else
                {
                    // fallback to last month
                    var firstOfThisMonth = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                    start = firstOfThisMonth.AddMonths(-1);
                    end = firstOfThisMonth.AddTicks(-1);
                }
            }

            // Query CommandeDetails for paid orders in range
            // Note: we only consider orders with Statut == "paid"
            var detailsQ = _db.CommandeDetails
                .Include(cd => cd.Commande) // used for CreatedAt and Statut
                .Where(cd => cd.Commande.CreatedAt >= start && cd.Commande.CreatedAt <= end && cd.Commande.Statut == "paid");

            if (categoryId.HasValue)
            {
                // join through Produit => filter by CategoryId
                detailsQ = detailsQ.Where(cd => cd.Produit != null && cd.Produit.CategoryId == categoryId.Value);
                // If Produit navigation isn't loaded by default in DB mapping, we will still filter later by joining products.
            }

            // Group by ProduitId using EF-native group to keep it server-side
            var grouped = await detailsQ
                .GroupBy(cd => cd.ProduitId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(x => (int?)x.Quantite) ?? 0,
                    Revenue = g.Sum(x => (decimal?)x.PrixUnitaire * x.Quantite) ?? 0m
                })
                .OrderByDescending(x => x.Quantity)
                .ThenByDescending(x => x.Revenue)
                .ToListAsync();

            if (!grouped.Any())
            {
                Console.WriteLine("No sales found for the chosen period / filters.");
                return;
            }

            var prodIds = grouped.Select(g => g.ProductId).Distinct().ToList();

            var products = await _db.Produits
                .Include(p => p.Category)
                .Where(p => prodIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            // Build final result list with product names & category
            var enriched = grouped
                .Select((g, idx) =>
                {
                    products.TryGetValue(g.ProductId, out var prod);
                    return new
                    {
                        Rank = idx + 1,
                        ProductId = g.ProductId,
                        Name = prod?.Nom ?? $"#{g.ProductId}",
                        Category = prod?.Category?.Nom ?? "—",
                        Quantity = g.Quantity,
                        Revenue = g.Revenue
                    };
                })
                .Take(top)
                .ToList();

            // Print heading
            Console.WriteLine("---- Best Sellers Report ----");
            Console.WriteLine($"Period: {start:u} -> {end:u}");
            if (categoryId.HasValue) Console.WriteLine($"Category filter: {categoryId.Value}");
            Console.WriteLine($"Showing top {enriched.Count} products\n");

            // Print table
            Console.WriteLine($"{"#",3}  {"Product",-30} {"Category",-15} {"Qty",6} {"Revenue",12}");
            Console.WriteLine(new string('-', 70));
            foreach (var r in enriched)
            {
                Console.WriteLine($"{r.Rank,3}  {Truncate(r.Name,30),-30} {Truncate(r.Category,15),-15} {r.Quantity,6} {r.Revenue,12:N2}");
            }

            // Totals (optional)
            var totalQty = enriched.Sum(x => x.Quantity);
            var totalRev = enriched.Sum(x => x.Revenue);
            Console.WriteLine(new string('-', 70));
            Console.WriteLine($"{"",41} Total: {totalQty,6} {totalRev,12:N2}");
        }

        private static string Truncate(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            return s.Length <= max ? s : s.Substring(0, max - 1) + "…";
        }
    }
}
