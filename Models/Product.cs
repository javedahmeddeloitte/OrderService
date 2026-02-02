namespace OrderService.API.Models
{
    public class Product
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = default!;
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string? Sku { get; set; }
        public string ParentCategoryName { get; set; } = default!;
        public string SubCategoryName { get; set; } = default!;
    }

}



