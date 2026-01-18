using System.ComponentModel.DataAnnotations;

namespace OutboxDesignPattern.Request
{
    public class CreateOrderRequest
    {
        [Required]
        [EmailAddress]
        public string CustomerEmail { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Total amount must be greater than 0")]
        public decimal TotalAmount { get; set; }
    }
}
