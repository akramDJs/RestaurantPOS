using System;
using System.Collections.Generic;
using Restaurant.Data.Entities;

namespace Restaurant.Data.Entities
{
    public class Utilisateur
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string MotDePasse { get; set; } = string.Empty;
        public string Role { get; set; } = "caissier"; // admin | caissier
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Relations
        public ICollection<Commande> Commandes { get; set; } = new List<Commande>();
    }
}
