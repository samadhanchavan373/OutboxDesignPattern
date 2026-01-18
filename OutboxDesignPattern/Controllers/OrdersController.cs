using Microsoft.AspNetCore.Mvc;
using OutboxDesignPattern.EF;
using OutboxDesignPattern.Request;
using OutboxDesignPattern.Services;
using Microsoft.EntityFrameworkCore;
using OutboxDesignPattern.Publishers;
using OutboxDesignPattern.Response;

namespace OutboxDesignPattern.Controllers
{

    // Orders Controller
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ApplicationDbContext _context;
        private readonly ILogger<OrdersController> _logger;

        public OrdersController(
            IOrderService orderService,
            ApplicationDbContext context,
            ILogger<OrdersController> logger)
        {
            _orderService = orderService;
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Creates a new order and stores the event in outbox
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<CreateOrderResponse>> CreateOrder([FromBody] CreateOrderRequest request)
        {
            try
            {
                _logger.LogInformation($"Creating order for customer: {request.CustomerEmail}");

                var orderId = await _orderService.CreateOrderAsync(
                    request.CustomerEmail,
                    request.TotalAmount);

                var response = new CreateOrderResponse
                {
                    OrderId = orderId,
                    CustomerEmail = request.CustomerEmail,
                    TotalAmount = request.TotalAmount,
                    CreatedAt = DateTime.UtcNow,
                    Message = "Order created successfully. Event has been queued for processing."
                };

                return CreatedAtAction(
                    nameof(GetOrder),
                    new { id = orderId },
                    response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create order");
                return StatusCode(500, new { message = "An error occurred while creating the order" });
            }
        }

        /// <summary>
        /// Gets an order by ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<GetOrderResponse>> GetOrder(Guid id)
        {
            try
            {
                var order = await _context.Orders
                    .FirstOrDefaultAsync(o => o.Id == id);

                if (order == null)
                {
                    return NotFound(new { message = $"Order with ID {id} not found" });
                }

                var response = new GetOrderResponse
                {
                    Id = order.Id,
                    CustomerEmail = order.CustomerEmail,
                    TotalAmount = order.TotalAmount,
                    CreatedAt = order.CreatedAt
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to retrieve order {id}");
                return StatusCode(500, new { message = "An error occurred while retrieving the order" });
            }
        }

        /// <summary>
        /// Gets all orders with pagination
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GetOrderResponse>>> GetOrders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var orders = await _context.Orders
                    .OrderByDescending(o => o.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(o => new GetOrderResponse
                    {
                        Id = o.Id,
                        CustomerEmail = o.CustomerEmail,
                        TotalAmount = o.TotalAmount,
                        CreatedAt = o.CreatedAt
                    })
                    .ToListAsync();

                return Ok(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve orders");
                return StatusCode(500, new { message = "An error occurred while retrieving orders" });
            }
        }

        /// <summary>
        /// Gets orders by customer email
        /// </summary>
        [HttpGet("customer/{email}")]
        public async Task<ActionResult<IEnumerable<GetOrderResponse>>> GetOrdersByCustomer(string email)
        {
            try
            {
                if (!IsValidEmail(email))
                {
                    return BadRequest(new { message = "Invalid email format" });
                }

                var orders = await _context.Orders
                    .Where(o => o.CustomerEmail.ToLower() == email.ToLower())
                    .OrderByDescending(o => o.CreatedAt)
                    .Select(o => new GetOrderResponse
                    {
                        Id = o.Id,
                        CustomerEmail = o.CustomerEmail,
                        TotalAmount = o.TotalAmount,
                        CreatedAt = o.CreatedAt
                    })
                    .ToListAsync();

                return Ok(orders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to retrieve orders for customer {email}");
                return StatusCode(500, new { message = "An error occurred while retrieving customer orders" });
            }
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}
