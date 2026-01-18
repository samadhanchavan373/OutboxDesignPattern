namespace OutboxDesignPattern.Response
{
    public class CreateOrderResponse
    {
        public Guid OrderId { get; set; }
        public string CustomerEmail { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Message { get; set; }
    }
}
