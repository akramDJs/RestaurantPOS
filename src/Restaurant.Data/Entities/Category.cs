using System;
using System.Collections.Generic;
using Restaurant.Data.Entities;

namespace Restaurant.Data.Entities
{
    public class Category
    {
        public int Id { get; set; }
        public string Nom { get; set; } = null!;
        public string? Description { get; set; }

        // Relations
public ICollection<Produit> Produits { get; set; } = new List<Produit>();
    }
}
