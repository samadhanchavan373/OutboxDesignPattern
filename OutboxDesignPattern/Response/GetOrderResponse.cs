namespace OutboxDesignPattern.Response
{
    public class GetOrderResponse
    {
        public Guid Id { get; set; }
        public string CustomerEmail { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
