using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;

namespace Restaurant.Tools.Commands
{
    public class ListTerminalsCommandHandler
    {
        private readonly RestaurantContext _db;

        public ListTerminalsCommandHandler(RestaurantContext db) => _db = db;

        public async Task ExecuteAsync()
        {
            var terminals = await _db.Terminals.ToListAsync();
            if (terminals.Count == 0)
            {
                Console.WriteLine("No terminals found.");
                return;
            }

            Console.WriteLine("---- Terminals ----");
            foreach (var t in terminals)
            {
                Console.WriteLine($"ID: {t.Id}, Name: {t.Nom}, Description: {t.Description}");
            }
        }
    }
}
