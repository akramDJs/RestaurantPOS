using System.Collections.Generic;

namespace Restaurant.Data.Entities
{
    public class Produit
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public decimal Prix { get; set; }
        public int Stock { get; set; }
        public bool Disponible { get; set; }

        // ✅ FK vers Category
        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        // ✅ Relation avec CommandeDetail
 public ICollection<CommandeDetail> CommandeDetails { get; set; } = new List<CommandeDetail>();    }
}
