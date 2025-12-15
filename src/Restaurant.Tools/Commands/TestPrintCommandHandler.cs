using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;

namespace Restaurant.Tools.Commands
{
    public class TestPrintCommandHandler
    {
        private readonly RestaurantContext _db;
        public TestPrintCommandHandler(RestaurantContext db) => _db = db;

        // usage: test-print <printerId> "<text...>"
        public async Task ExecuteAsync(string[] args)
        {
            if (args.Length < 3)
            {
                Console.WriteLine("Usage: test-print <printerId> <text>");
                return;
            }

            if (!int.TryParse(args[1], out int pid))
            {
                Console.WriteLine("Invalid printer id.");
                return;
            }

            var text = args[2];
            var printer = await _db.Printers.FirstOrDefaultAsync(p => p.Id == pid);
            if (printer == null)
            {
                Console.WriteLine("Printer not found.");
                return;
            }

            // create a job and let worker process, or send immediately (we create a queued job)
            var job = new Restaurant.Data.Entities.PrintJob
            {
                PrinterId = printer.Id,
                Payload = text,
                Priority = 100,
                Status = "queued",
                CreatedAt = DateTime.UtcNow
            };
            await _db.PrintJobs.AddAsync(job);
            await _db.SaveChangesAsync();

            Console.WriteLine($"Test print job queued (JobId {job.Id}) for printer {printer.Nom}. Start worker to process it or run 'run-print-worker'.");
        }
    }
}
