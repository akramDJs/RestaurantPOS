using System.Collections.Generic;

namespace Restaurant.Data.Entities
{
    public class Terminal
    {
        public int Id { get; set; }

        // human label for the terminal (e.g. "Caisse 1", "WaiterPad-2", "KitchenPrinter-Pizza")
        public string Nom { get; set; } = null!;

        // optional description / location
        public string? Description { get; set; }

        // navigation: which caisses were opened from this terminal
        public List<Caisse> Caisses { get; set; } = new();
    }
}
