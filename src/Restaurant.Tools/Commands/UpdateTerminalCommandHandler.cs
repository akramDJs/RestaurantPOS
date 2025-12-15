using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class UpdateTerminalCommandHandler
    {
        private readonly RestaurantContext _db;

        public UpdateTerminalCommandHandler(RestaurantContext db) => _db = db;

        // Usage: update-terminal <terminalId> "<newName>" "<newDescription>"
        public async Task ExecuteAsync(int terminalId, string newName, string? newDescription = null)
        {
            var terminal = await _db.Terminals.FirstOrDefaultAsync(t => t.Id == terminalId);
            if (terminal == null)
            {
                Console.WriteLine($"Terminal {terminalId} not found.");
                return;
            }

            if (string.IsNullOrWhiteSpace(newName))
            {
                Console.WriteLine("Name cannot be empty.");
                return;
            }

            terminal.Nom = newName.Trim();
            terminal.Description = string.IsNullOrWhiteSpace(newDescription) ? null : newDescription.Trim();

            await _db.SaveChangesAsync();

            Console.WriteLine($"Terminal {terminalId} updated. Name: '{terminal.Nom}', Description: '{terminal.Description ?? "<none>"}'");
        }
    }
}
