using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;

namespace Restaurant.Tools.Commands
{
    public class ListPrintersCommandHandler
    {
        private readonly RestaurantContext _db;

        public ListPrintersCommandHandler(RestaurantContext db) => _db = db;

        // Usage: list-printers
        public async Task ExecuteAsync()
        {
            var printers = await _db.Printers
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .ToListAsync();

            if (!printers.Any())
            {
                Console.WriteLine("No printers found.");
                return;
            }

            Console.WriteLine("---- Printers ----");
            foreach (var p in printers)
            {
                Console.WriteLine($"ID: {p.Id}, Name: {p.Nom}, Type: {p.Type ?? "n/a"}, Enabled: {p.Enabled}, Connection: {p.ConnectionInfo ?? "n/a"}");
                if (!string.IsNullOrWhiteSpace(p.Description))
                    Console.WriteLine($"    Desc: {p.Description}");
            }
        }
    }
}
