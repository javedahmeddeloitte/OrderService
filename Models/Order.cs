using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OrderService.API.Models
{
    public class Order
    {
        [BsonId]
        public ObjectId Id { get; set; }
        public string OrderId { get; set; }
        public string UserId { get; set; } = default!;
        public List<OrderItem> Items { get; set; } = new();
        public string Address { get; set; }

        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "CREATED";
    }
}
