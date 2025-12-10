using ECommerceWeb.Hubs;
using ECommerceWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ECommerceWeb.Controllers
{
    public class OrdersController : Controller
    {
        private readonly EcommerceDbContext _ctx;
        private readonly IHubContext<StockHub> _hubContext;

        public OrdersController(EcommerceDbContext ctx, IHubContext<StockHub> hubContext)
        {
            _ctx = ctx;
            _hubContext = hubContext;
        }

        private Guid? UserId => Guid.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : null;
        private string Role => HttpContext.Session.GetString("UserRole") ?? "";

        public async Task<IActionResult> Index()
        {
            if (string.IsNullOrEmpty(Role)) return RedirectToAction("Login", "Account");

            IQueryable<Order> q = _ctx.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product);

            if (Role == "Buyer") q = q.Where(o => o.BuyerId == UserId);
            else if (Role == "Seller")
                q = q.Where(o => o.OrderDetails.Any(od => od.Product.SellerId == UserId));

            return View(await q.ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _ctx.Orders
                .Include(o => o.Buyer)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .ThenInclude(p => p.Seller)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            if (Role == "Buyer" && order.BuyerId != UserId) return Forbid();
            if (Role == "Seller" && !order.OrderDetails.Any(od => od.Product.SellerId == UserId)) return Forbid();

            return View(order);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder()
        {
            if (Role != "Buyer") return Forbid();

            var cartItems = await _ctx.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == UserId!.Value)
                .ToListAsync();

            if (!cartItems.Any()) return BadRequest("Giỏ hàng trống.");

            var order = new Order
            {
                BuyerId = UserId.Value,
                TotalAmount = cartItems.Sum(c => c.Quantity * c.Product.Price),
                Status = "Pending"
            };

            var productsToUpdate = new Dictionary<int, int>();

            foreach (var item in cartItems)
            {
                if (item.Product.Stock < item.Quantity)
                {
                    return BadRequest($"Không đủ hàng: {item.Product.Name} (Tồn kho: {item.Product.Stock}). Vui lòng điều chỉnh giỏ hàng.");
                }

                item.Product.Stock -= item.Quantity;
                productsToUpdate.Add(item.ProductId, item.Product.Stock);

                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Product.Price
                });
            }

            _ctx.Orders.Add(order);
            _ctx.CartItems.RemoveRange(cartItems);
            await _ctx.SaveChangesAsync();

            foreach (var product in productsToUpdate)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate",
                    product.Key,
                    product.Value);
            }

            return RedirectToAction("Details", new { id = order.Id });
        }

    }
}