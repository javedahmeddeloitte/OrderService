using MongoDB.Driver;
using OrderService.API.Models;

namespace OrderService.API.Service
{
    public class LoggerService
    {
        private IMongoCollection<LogModel> _log;

        public LoggerService()
        {
            // ❌ hardcoded config
            var client = new MongoClient("mongodb://localhost:27017");
            var logger = client.GetDatabase("LogsDB");
        }

    }
}
