namespace Restaurant.Data.Entities;
public class Order
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateTime OpenedAt { get; set; } = DateTime.Now;
    public DateTime? ClosedAt { get; set; }
    public string Status { get; set; } = "OPEN";
    public decimal Total { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}
