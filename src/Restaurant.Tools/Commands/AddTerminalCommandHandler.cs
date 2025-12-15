using System;
using System.Threading.Tasks;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class AddTerminalCommandHandler
    {
        private readonly RestaurantContext _db;

        public AddTerminalCommandHandler(RestaurantContext db) => _db = db;

        public async Task ExecuteAsync(string name, string? description = null)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Terminal name is required.");
                return;
            }

            var terminal = new Terminal
            {
                Nom = name,
                Description = description
            };

            _db.Terminals.Add(terminal);
            await _db.SaveChangesAsync();

            Console.WriteLine($"Terminal created. Id: {terminal.Id}, Name: {terminal.Nom}");
        }
    }
}
