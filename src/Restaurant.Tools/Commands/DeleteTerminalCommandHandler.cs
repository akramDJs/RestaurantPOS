using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;

namespace Restaurant.Tools.Commands
{
    public class DeleteTerminalCommandHandler
    {
        private readonly RestaurantContext _db;

        public DeleteTerminalCommandHandler(RestaurantContext db) => _db = db;

        // Usage: delete-terminal <terminalId> [--force|-f]
        // If --force: clear references (Paiements.TerminalId, Caisses.TerminalId) then delete.
        public async Task ExecuteAsync(int terminalId, bool force = false)
        {
            var terminal = await _db.Terminals.FirstOrDefaultAsync(t => t.Id == terminalId);
            if (terminal == null)
            {
                Console.WriteLine($"Terminal {terminalId} not found.");
                return;
            }

            var caissesCount = await _db.Caisses.CountAsync(c => c.TerminalId == terminalId);
            var paiementsCount = await _db.Paiements.CountAsync(p => p.TerminalId == terminalId);

            if (!force && (caissesCount > 0 || paiementsCount > 0))
            {
                Console.WriteLine($"Terminal {terminalId} ('{terminal.Nom}') is referenced by other rows:");
                Console.WriteLine($" - Caisses: {caissesCount}");
                Console.WriteLine($" - Paiements: {paiementsCount}");
                Console.WriteLine();
                Console.WriteLine("Refusing to delete to avoid breaking data integrity.");
                Console.WriteLine("If you want to proceed and clear those references, run:");
                Console.WriteLine($"  dotnet run --project src/Restaurant.Tools -- delete-terminal {terminalId} --force");
                Console.WriteLine("This will set TerminalId = NULL on related Paiements and Caisses, then delete the terminal.");
                return;
            }

            // force path: clear references then delete
            try
            {
                await using var tx = await _db.Database.BeginTransactionAsync();

                if (paiementsCount > 0)
                {
                    var payments = await _db.Paiements.Where(p => p.TerminalId == terminalId).ToListAsync();
                    foreach (var p in payments) p.TerminalId = null;
                    await _db.SaveChangesAsync();
                }

                if (caissesCount > 0)
                {
                    var caisses = await _db.Caisses.Where(c => c.TerminalId == terminalId).ToListAsync();
                    foreach (var c in caisses) c.TerminalId = null;
                    await _db.SaveChangesAsync();
                }

                _db.Terminals.Remove(terminal);
                await _db.SaveChangesAsync();

                await tx.CommitAsync();

                Console.WriteLine($"Terminal {terminalId} ('{terminal.Nom}') was deleted. Cleared {caissesCount} caisses and {paiementsCount} paiements references.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error while deleting terminal: " + ex.Message);
                // no rethrow so CLI continues gracefully
            }
        }
    }
}
