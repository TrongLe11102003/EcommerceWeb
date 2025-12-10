using Microsoft.AspNetCore.Mvc;
using ECommerceWeb.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using ECommerceWeb.Hubs;
using System.IO;

namespace ECommerceWeb.Controllers
{
    public class ProductsController : Controller
    {
        private readonly EcommerceDbContext _ctx;
        private readonly IHubContext<StockHub> _hubContext;

        public ProductsController(EcommerceDbContext ctx, IHubContext<StockHub> hubContext)
        {
            _ctx = ctx;
            _hubContext = hubContext;
        }

        private Guid? UserId => Guid.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : null;
        private string Role => HttpContext.Session.GetString("UserRole") ?? "";

        public async Task<IActionResult> Index()
            => View(await _ctx.Products.Include(p => p.Seller).ToListAsync());

        public async Task<IActionResult> Details(int id)
        {
            var p = await _ctx.Products.Include(p => p.Seller).FirstOrDefaultAsync(x => x.Id == id);
            return p == null ? NotFound() : View(p);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (Role != "Seller" && Role != "Admin") return RedirectToAction("Login", "Account");
            return View(new Product());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product p, IFormFile? imageFile)
        {
            ModelState.Remove("Seller");
            if (!ModelState.IsValid)
            {
                return View(p);
            }

            if (Role != "Seller" && Role != "Admin") return Forbid();

            if (imageFile != null && imageFile.Length > 0)
            {
                var fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                p.ImageUrl = "/uploads/" + fileName;
            }

            p.SellerId = UserId!.Value;
            _ctx.Products.Add(p);
            await _ctx.SaveChangesAsync();

            await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate",
                                                    p.Id,
                                                    p.Stock);

            return RedirectToAction("Index");
        }


        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var p = await _ctx.Products.FindAsync(id);
            if (p == null) return NotFound();
            if (Role != "Admin" && p.SellerId != UserId) return Forbid();
            return View(p);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product p, IFormFile? imageFile)
        {
            ModelState.Remove("Seller");
            if (!ModelState.IsValid) return View(p);

            var existing = await _ctx.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == p.Id);
            if (existing == null) return NotFound();
            if (Role != "Admin" && existing.SellerId != UserId) return Forbid();

            int oldStock = existing.Stock;

            var productToUpdate = await _ctx.Products.FindAsync(p.Id);
            if (productToUpdate == null) return NotFound();

            productToUpdate.Name = p.Name;
            productToUpdate.Description = p.Description;
            productToUpdate.Price = p.Price;
            productToUpdate.Stock = p.Stock;

            if (imageFile != null && imageFile.Length > 0)
            {
                if (!string.IsNullOrEmpty(existing.ImageUrl))
                {
                    var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existing.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                var fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                    await imageFile.CopyToAsync(stream);

                productToUpdate.ImageUrl = "/uploads/" + fileName;
            }

            await _ctx.SaveChangesAsync();

            if (oldStock != productToUpdate.Stock)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate",
                                                        productToUpdate.Id,
                                                        productToUpdate.Stock);
            }

            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _ctx.Products.FindAsync(id);
            if (p == null) return NotFound();
            if (Role != "Admin" && p.SellerId != UserId) return Forbid();

            if (!string.IsNullOrEmpty(p.ImageUrl))
            {
                var oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", p.ImageUrl.TrimStart('/'));
                if (System.IO.File.Exists(oldPath))
                    System.IO.File.Delete(oldPath);
            }

            _ctx.Products.Remove(p);
            await _ctx.SaveChangesAsync();

            await _hubContext.Clients.All.SendAsync("ReceiveStockUpdate", id, 0);
            return RedirectToAction("Index");
        }
    }
}