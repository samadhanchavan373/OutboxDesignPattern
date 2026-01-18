namespace OutboxDesignPattern.Response
{
    public class OutboxEventResponse
    {
        public Guid Id { get; set; }
        public string EventType { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsProcessed { get; set; }
        public DateTime? ProcessedAt { get; set; }
    }
}
