using System;
using System.Collections.Generic;
using Restaurant.Data.Entities;

namespace Restaurant.Data.Entities
{
    public class TableRestaurant
    {
        public int Id { get; set; }
        public int Numero { get; set; }
        public string Statut { get; set; } = "libre"; // libre | occupee

        // Relations
        public ICollection<Commande> Commandes { get; set; } = new List<Commande>();
    }
}
