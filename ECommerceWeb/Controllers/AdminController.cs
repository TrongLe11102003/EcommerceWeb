using Microsoft.AspNetCore.Mvc;
using ECommerceWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceWeb.Controllers
{
    public class AdminController : Controller
    {
        private readonly EcommerceDbContext _ctx;
        public AdminController(EcommerceDbContext ctx) => _ctx = ctx;

        private bool IsAdmin => HttpContext.Session.GetString("UserRole") == "Admin";

        public IActionResult Index() => IsAdmin ? View() : RedirectToAction("Login", "Account");

        public async Task<IActionResult> ManageUsers()
            => IsAdmin ? View(await _ctx.Users.ToListAsync()) : RedirectToAction("Login", "Account");

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            if (!IsAdmin) return Forbid();
            var user = await _ctx.Users.FindAsync(id);
            if (user != null)
            {
                _ctx.Users.Remove(user);
                await _ctx.SaveChangesAsync();
            }
            return RedirectToAction("ManageUsers");
        }
    }
}