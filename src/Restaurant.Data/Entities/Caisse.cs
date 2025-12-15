using System;

namespace Restaurant.Data.Entities
{
    public class Caisse
    {
        public int Id { get; set; }

        // Montant au moment de l'ouverture
        public decimal Ouverture { get; set; }

        // Montant compté à la fermeture. 0 = encore ouverte (or nullable if you prefer)
        public decimal Fermeture { get; set; }

        // Total des paiements pendant le shift
        public decimal Revenu { get; set; }

        // Différence (Fermeture - (Ouverture + Revenu))
        public decimal Ecart { get; set; }

        // Date/heure d'ouverture (on l'utilise pour filtrer les paiements du shift)
        public DateTime CreatedAt { get; set; }

        // who opened the caisse (optional)
        public int? UtilisateurId { get; set; }
        public Utilisateur? Utilisateur { get; set; }

        // who closed the caisse (optional) -> added field
        public int? ClosedByUtilisateurId { get; set; }
        public Utilisateur? ClosedByUtilisateur { get; set; }

        // terminal used to open the caisse (optional) -> added field
        public int? TerminalId { get; set; }
        public Terminal? Terminal { get; set; }
    }
}
