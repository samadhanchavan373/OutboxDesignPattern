using Microsoft.AspNetCore.Http.HttpResults;

namespace OutboxDesignPattern.Models
{

  
        public class Order
        {
            public Guid Id { get; set; }
            public string CustomerEmail { get; set; }
            public decimal TotalAmount { get; set; }
            public DateTime CreatedAt { get; set; }
        }


}
