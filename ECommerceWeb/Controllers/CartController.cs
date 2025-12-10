using Microsoft.AspNetCore.Mvc;
using ECommerceWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceWeb.Controllers
{
    public class CartController : Controller
    {
        private readonly EcommerceDbContext _ctx;
        public CartController(EcommerceDbContext ctx) => _ctx = ctx;

        private Guid UserId => Guid.Parse(HttpContext.Session.GetString("UserId")!);
        private bool IsBuyer => HttpContext.Session.GetString("UserRole") == "Buyer";

        public async Task<IActionResult> Index()
        {
            if (!IsBuyer) return RedirectToAction("Login", "Account");
            var items = await _ctx.CartItems
                .Include(c => c.Product).ThenInclude(p => p.Seller)
                .Where(c => c.UserId == UserId)
                .ToListAsync();
            return View(items);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            if (!IsBuyer) return Forbid();
            var product = await _ctx.Products.FindAsync(productId);
            if (product == null || product.Stock < quantity)
                return BadRequest("Đã hết hàng.");

            var exist = await _ctx.CartItems
                .FirstOrDefaultAsync(c => c.UserId == UserId && c.ProductId == productId);

            if (exist != null)
                exist.Quantity += quantity;
            else
                _ctx.CartItems.Add(new CartItem { UserId = UserId, ProductId = productId, Quantity = quantity });

            await _ctx.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int id, int quantity)
        {
            if (!IsBuyer) return Forbid();
            if (quantity < 1) return BadRequest("Số lượng phải lớn hơn 0.");

            var cartItem = await _ctx.CartItems
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == UserId);

            if (cartItem == null) return NotFound();

            if (quantity > cartItem.Product.Stock)
            {
                return Json(new
                {
                    success = false,
                    message = $"Sản phẩm '{cartItem.Product.Name}' chỉ còn {cartItem.Product.Stock} sản phẩm trong kho.",
                    currentStock = cartItem.Product.Stock
                });
            }

            cartItem.Quantity = quantity;
            await _ctx.SaveChangesAsync();

            decimal newSubtotal = cartItem.Quantity * cartItem.Product.Price;
            decimal newTotal = await _ctx.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == UserId)
                .SumAsync(c => c.Quantity * c.Product.Price);

            return Json(new
            {
                success = true,
                newSubtotal = newSubtotal.ToString("N0"),
                newTotal = newTotal.ToString("N0")
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            if (!IsBuyer) return Forbid();
            var item = await _ctx.CartItems.FindAsync(id);
            if (item != null && item.UserId == UserId)
            {
                _ctx.CartItems.Remove(item);
                await _ctx.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
    }
}