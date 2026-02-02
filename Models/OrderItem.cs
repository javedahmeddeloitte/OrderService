namespace OrderService.API.Models
{
    public class OrderItem
    {
        public string ProductId { get; set; } = default!;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
    }

    public class OrderRequestModel
    {
        public string ProductId { get; set; } = default!;
        public int Quantity { get; set; }
    }
}
