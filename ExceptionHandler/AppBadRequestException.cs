namespace OrderService.API.ExceptionHandler
{
    public class AppBadRequestException : Exception
    {
        public AppBadRequestException(string message)
            : base(message)
        {
        }
    }
}
