using System;
using System.Threading.Tasks;
using Restaurant.Data;
using Restaurant.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Restaurant.Tools.Commands
{
    public class OpenCaisseCommandHandler
    {
        private readonly RestaurantContext _db;

        public OpenCaisseCommandHandler(RestaurantContext db)
        {
            _db = db;
        }

        // terminalId optional
        public async Task ExecuteAsync(int userId, decimal ouverture, int? terminalId = null)
        {
            var user = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                Console.WriteLine("Utilisateur introuvable.");
                return;
            }

            // optional verify terminal exists
            if (terminalId.HasValue)
            {
                var terminalExists = await _db.Terminals.AnyAsync(t => t.Id == terminalId.Value);
                if (!terminalExists)
                {
                    Console.WriteLine($"Terminal {terminalId.Value} not found. Creating caisse without a terminal.");
                    terminalId = null;
                }
            }

            var caisse = new Caisse
            {
                UtilisateurId = userId,
                Ouverture = ouverture,
                Fermeture = 0m,
                Revenu = 0m,
                Ecart = 0m,
                CreatedAt = DateTime.UtcNow,
                TerminalId = terminalId
            };

            _db.Caisses.Add(caisse);
            await _db.SaveChangesAsync();

            Console.WriteLine($"Caisse ouverte (Id: {caisse.Id}) par {user.Nom}, montant d'ouverture : {ouverture:N2}");
        }
    }
}
