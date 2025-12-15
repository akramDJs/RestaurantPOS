using System;

namespace Restaurant.Data.Entities
{
    public class Paiement
    {
        public int Id { get; set; }
        public int CommandeId { get; set; }
        public decimal Montant { get; set; }

        // method: espece | carte | mobile | autre
        public string Methode { get; set; } = "espece";

        // store UTC timestamps
        public DateTime Date { get; set; } = DateTime.UtcNow;

        // Optional: which terminal (till/printer) processed this payment
        public int? TerminalId { get; set; }
        public Terminal? Terminal { get; set; }

        // Navigation
        public Commande? Commande { get; set; }
    }
}
