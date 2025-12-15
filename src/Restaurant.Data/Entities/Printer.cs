using System.Collections.Generic;

namespace Restaurant.Data.Entities
{
    public class Printer
    {
        public int Id { get; set; }

        // Friendly name, e.g. "Kitchen - Pizza" or "Receipt - Caisse 1"
        public string Nom { get; set; } = null!;

        // Optional description or location
        public string? Description { get; set; }

        // Optional: connection info for network/printer driver (IP:port / device path / identifier)
        public string? ConnectionInfo { get; set; }

        // Type tag (e.g. "kitchen", "receipt", "bar")
        public string? Type { get; set; }

        // Whether this printer is enabled
        public bool Enabled { get; set; } = true;

          // templating string — simple placeholders: {orderId}, {items}, {user}, etc.
        public string? Template { get; set; } = "Order #{orderId}\\n{items}\\n";

        // Navigation: print jobs queued/sent to this printer
        public List<PrintJob> PrintJobs { get; set; } = new();
    }
}
