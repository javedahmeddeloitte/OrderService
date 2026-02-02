namespace OrderService.API.Service
{
    public class PaymentResponseModel
    {
        public Guid OrderId { get; set; }
        public string Status { get; set; }
        public string IdempotencyKey { get; set; }
    }
}
