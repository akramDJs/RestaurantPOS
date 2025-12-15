using System;
using System.Threading.Tasks;
using Restaurant.Data;
using Microsoft.EntityFrameworkCore;

namespace Restaurant.Tools.Commands
{
    public class UpdatePrinterCommandHandler
    {
        private readonly RestaurantContext _db;

        public UpdatePrinterCommandHandler(RestaurantContext db) => _db = db;

        // Usage: update-printer <id> [name] [description] [connectionInfo] [type] [enabled(true|false)]
        // Provide only the fields you want to change; use empty string "" to set null for description/connectionInfo/type.
        public async Task ExecuteAsync(string[] args)
        {
            if (args.Length < 2 || !int.TryParse(args[1], out int id))
            {
                Console.WriteLine("Usage: update-printer <id> [name] [description] [connectionInfo] [type] [enabled(true|false)]");
                return;
            }

            var printer = await _db.Printers.FirstOrDefaultAsync(p => p.Id == id);
            if (printer == null)
            {
                Console.WriteLine($"Printer {id} not found.");
                return;
            }

            // args[2] = name (optional)
            if (args.Length >= 3 && !string.IsNullOrEmpty(args[2]))
                printer.Nom = args[2];

            // args[3] = description (optional)
            if (args.Length >= 4)
                printer.Description = string.IsNullOrEmpty(args[3]) ? null : args[3];

            // args[4] = connectionInfo (optional)
            if (args.Length >= 5)
                printer.ConnectionInfo = string.IsNullOrEmpty(args[4]) ? null : args[4];

            // args[5] = type (optional)
            if (args.Length >= 6)
                printer.Type = string.IsNullOrEmpty(args[5]) ? null : args[5];

            // args[6] = enabled (optional)
            if (args.Length >= 7 && bool.TryParse(args[6], out bool en))
                printer.Enabled = en;

            await _db.SaveChangesAsync();
            Console.WriteLine($"Printer {printer.Id} updated.");
        }
    }
}
