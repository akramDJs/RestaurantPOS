using System;
using System.Collections.Generic;

namespace Restaurant.Data.Entities
{
    public class Commande
    {
        public int Id { get; set; }
        public int UtilisateurId { get; set; }
        public Utilisateur Utilisateur { get; set; } = null!;
        public int TableRestaurantId { get; set; }
        public TableRestaurant TableRestaurant { get; set; } = null!;
        public DateTime DateCommande { get; set; }
        public string Statut { get; set; } = "en_attente";

 public DateTime CreatedAt { get; set; } = DateTime.Now;  // ✅ ajout

        // ✅ Relations
        public List<CommandeDetail> CommandeDetails { get; set; } = new();

        // ✅ Paiements (if you want)
        public List<Paiement> Paiements { get; set; } = new();

        // ✅ Calcul du total (propriété calculée, pas stockée en DB)
        public decimal Total => CommandeDetails != null 
            ? CommandeDetails.Sum(cd => cd.PrixUnitaire * cd.Quantite) 
            : 0;
    }
}
