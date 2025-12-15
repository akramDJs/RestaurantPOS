using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;

namespace Restaurant.Tools.Commands
{
    public class DeletePrinterCommandHandler
    {
        private readonly RestaurantContext _db;

        public DeletePrinterCommandHandler(RestaurantContext db) => _db = db;

        // Usage: delete-printer <id>
        // NOTE: This will block deletion if there are PrintJobs referencing this printer.
        public async Task ExecuteAsync(int printerId)
        {
            var printer = await _db.Printers.FirstOrDefaultAsync(p => p.Id == printerId);
            if (printer == null)
            {
                Console.WriteLine($"Printer {printerId} not found.");
                return;
            }

            // check existing jobs
            var hasJobs = await _db.PrintJobs.AnyAsync(j => j.PrinterId == printerId);
            if (hasJobs)
            {
                Console.WriteLine("Cannot delete printer: there are print jobs referencing it. Remove or reassign those jobs first.");
                return;
            }

            _db.Printers.Remove(printer);
            await _db.SaveChangesAsync();

            Console.WriteLine($"Printer {printerId} deleted.");
        }
    }
}
