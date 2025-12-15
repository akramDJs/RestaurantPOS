namespace Restaurant.Data.Entities
{
    public class PrinterRoute
    {
        public int Id { get; set; }

        // target printer
        public int PrinterId { get; set; }
        public Printer? Printer { get; set; }

        // Either ProductId or CategoryId will be filled (nullable)
        public int? ProductId { get; set; }
        public int? CategoryId { get; set; }

        // higher priority routes first
        public int Priority { get; set; } = 0;

        // If true route by product; if false route by category
        public bool IsProductRule { get; set; } = false;
    }
}
