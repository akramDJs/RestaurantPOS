using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Restaurant.Data.Entities
{
    public class CommandeDetail
    {
        [Key]
        public int Id { get; set; }

        // --- Foreign Keys ---
        public int CommandeId { get; set; }
        public int ProduitId { get; set; }

        // --- Navigation Properties ---
        public Commande Commande { get; set; }
        public Produit Produit { get; set; }

        // --- Data ---
        public int Quantite { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PrixUnitaire { get; set; }   // ✅ saves the product price at order time
    }
}
