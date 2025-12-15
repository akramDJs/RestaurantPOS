using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Restaurant.Data;

namespace Restaurant.Tools.Commands
{
    public class CloseCaisseCommandHandler
    {
        private readonly RestaurantContext _db;

        public CloseCaisseCommandHandler(RestaurantContext db)
        {
            _db = db;
        }

        public async Task ExecuteAsync(int userId, decimal fermeture)
        {
            var user = await _db.Utilisateurs.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                Console.WriteLine("Utilisateur introuvable.");
                return;
            }

            var caisseToClose = await _db.Caisses
                .Where(c => c.Fermeture == 0m)
                .OrderByDescending(c => c.Id)
                .FirstOrDefaultAsync();

            if (caisseToClose == null)
            {
                Console.WriteLine("Aucune caisse ouverte à fermer.");
                return;
            }

            var revenus = await _db.Paiements
                .Where(p => p.Date >= caisseToClose.CreatedAt && p.Date <= DateTime.UtcNow)
                .SumAsync(p => (decimal?)p.Montant) ?? 0m;

            caisseToClose.Fermeture = fermeture;
            caisseToClose.Revenu = revenus;
            caisseToClose.Ecart = (caisseToClose.Ouverture + revenus) - fermeture;
            caisseToClose.ClosedByUtilisateurId = userId;

            await _db.SaveChangesAsync();

            Console.WriteLine($"Caisse {caisseToClose.Id} fermée par {user.Nom}");
            Console.WriteLine($"Ouverture : {caisseToClose.Ouverture:N2}");
            Console.WriteLine($"Revenu (paiements pendant le shift) : {revenus:N2}");
            Console.WriteLine($"Fermeture (compté) : {fermeture:N2}");
            Console.WriteLine($"Ecart : {caisseToClose.Ecart:N2}");
        }
    }
}
