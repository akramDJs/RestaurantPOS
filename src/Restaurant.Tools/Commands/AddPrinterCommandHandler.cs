using System;
using System.Threading.Tasks;
using Restaurant.Data;
using Restaurant.Data.Entities;

namespace Restaurant.Tools.Commands
{
    public class AddPrinterCommandHandler
    {
        private readonly RestaurantContext _db;

        public AddPrinterCommandHandler(RestaurantContext db) => _db = db;

        // Usage: add-printer "<name>" "<description>" "<connectionInfo>" "<type>" <enabled(true|false)>
        public async Task ExecuteAsync(string name, string? description = null, string? connectionInfo = null, string? type = null, bool enabled = true)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Printer name is required.");
                return;
            }

            var printer = new Printer
            {
                Nom = name.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                ConnectionInfo = string.IsNullOrWhiteSpace(connectionInfo) ? null : connectionInfo.Trim(),
                Type = string.IsNullOrWhiteSpace(type) ? null : type.Trim(),
                Enabled = enabled
            };

            await _db.Printers.AddAsync(printer);
            await _db.SaveChangesAsync();

            Console.WriteLine($"Printer added. Id: {printer.Id}, Name: {printer.Nom}");
        }
    }
}
