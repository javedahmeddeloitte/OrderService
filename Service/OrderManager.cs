using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Rewrite;
using MongoDB.Bson;
using MongoDB.Driver;
using OrderService.API.ExceptionHandler;
using OrderService.API.Models;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using static MongoDB.Driver.WriteConcern;

namespace OrderService.API.Service
{
    public class OrderManager // violates SOLID
    {
        private IMongoCollection<Order> _orders;
        private IMongoCollection<LogModel> _log;

        public OrderManager()
        {
            //  hardcoded config
            var client = new MongoClient("mongodb://localhost:27017");
            var db = client.GetDatabase("OrderDb");
            _orders = db.GetCollection<Order>("Orders");
            var logger = client.GetDatabase("LogsDB");
            _log = logger.GetCollection<LogModel>("Logs");
        }

        // ❌ validates, calculates, persists
        public async Task<Guid> CreateOrder(string userId, List<OrderRequestModel> items)
        {
            if (string.IsNullOrEmpty(userId) || items == null || items.Count == 0)
            {
                throw new AppBadRequestException("invalid userId or item quantity ");
            }
            var orderItems = new List<OrderItem>();
            decimal total = 0;
            foreach (var item in items)
            {
                var productDetails = await GetProductById(item.ProductId);
                var obj = new OrderItem();
                if (item.Quantity <= 0)
                    throw new Exception("Invalid quantity");

                total += item.Quantity * productDetails.Price;
                obj.Quantity = item.Quantity;
                obj.Price = productDetails.Price;
                obj.ProductId = productDetails.Id.ToString();
                orderItems.Add(obj);
            }

            var newOrderId = GenerateNewGuid();
            var order = new Order
            {
                OrderId = newOrderId,
                UserId = userId,
                Items = orderItems,
                TotalAmount = total,
                Status = "CREATED"
            };

            _orders.InsertOne(order); // ❌ direct DB
            var model = new LogModel()
            {
                CorelationId = GenerateNewGuid(),
                Event = "ORDER CREATED",
                Message = "Order created sucessfully",
                OrderId = GenerateNewGuid()
            };
            return Guid.Parse(newOrderId);
            await AddLogger(model);
             Console.WriteLine("Order created with multiple items");
        }

        public void ChangeStatus(string orderId, string newStatus)
        {
            var id = ObjectId.Parse(orderId);
            var order = _orders.Find(x => x.Id == id).First();

            if (order.Status == "CANCELLED")
                throw new Exception("Cannot update cancelled order");

            order.Status = newStatus; // ❌ no state machine
            _orders.ReplaceOne(x => x.Id == id, order);

            Console.WriteLine($"Order {orderId} status changed to {newStatus}");
        }

        public async Task<Order> GetOrderByOrderId(string orderId)
        {
            var normalized = Guid.Parse(orderId).ToString("D"); // lower-case with hyphens
            //var filter = Builders<Order>.Filter.Eq(o => o.OrderId, normalized);

            var result =  await _orders.Find(x => x.OrderId == normalized).FirstOrDefaultAsync();
            return result;
        }

        public List<Order> GetOrdersByUser(string userId)
        {
                var rest = _orders.Find(x => x.UserId == userId).ToList();
                return rest;
        }


        public async Task<Product> GetProductById(string productId)
        {
            try
            {
                using var client = new HttpClient();
                var res = await client.GetStringAsync(
                    $"https://localhost:44300/api/catalog/product/{productId}");

                return
                     JsonSerializer.Deserialize<Product>(
                        res,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch(Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            return null;
        }

        public async Task PlaceOrder(Guid orderId)
        {
            try
            {
                var orderDetails = await GetOrderByOrderId(orderId.ToString());
                var result = await IntitatePayment(orderDetails);
            }
            catch(Exception ex)
            {

            }
        }



        private async Task<bool> IntitatePayment(Order order)
        {
            try
            {
                var httpClient = new HttpClient();

                var url = "https://localhost:44351/api/payment/pay";
                var idempotencyKey = GenerateNewGuid();
                using var request = new HttpRequestMessage(HttpMethod.Post, url);

                // headers (match your curl)
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
                request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);

                // body (match your curl)
                request.Content = JsonContent.Create(new PaymentRequest(Guid.Parse(order.OrderId), order.TotalAmount, "string"));

                using var response = await httpClient.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();
                response.EnsureSuccessStatusCode();
                var result = JsonSerializer.Deserialize<PaymentResponseModel>(
                        responseBody,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return (result is null || result.Status.ToLower() == "fail" ) ? false : true;
                
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
            return true;
        }

        private async Task AddLogger(LogModel model)
        {
            _log.InsertOne(model);
        }

        private string GenerateNewGuid()
        {
            return Guid.NewGuid().ToString();
        }


    }
}
