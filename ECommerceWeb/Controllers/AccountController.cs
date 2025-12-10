using Microsoft.AspNetCore.Mvc;
using ECommerceWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace ECommerceWeb.Controllers
{
    public class AccountController : Controller
    {
        private readonly EcommerceDbContext _ctx;

        public AccountController(EcommerceDbContext ctx) => _ctx = ctx;

        [HttpGet] public IActionResult Register() => View();
        [HttpGet] public IActionResult Login() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(User user, string confirmPassword)
        {
            if (user.Password != confirmPassword)
            {
                ModelState.AddModelError("", "Mật khẩu không khớp.");
                return View(user);
            }

            if (await _ctx.Users.AnyAsync(u => u.Email == user.Email || u.UserName == user.UserName))
            {
                ModelState.AddModelError("", "Email hoặc tên đăng nhập đã tồn tại.");
                return View(user);
            }

            _ctx.Users.Add(user);
            await _ctx.SaveChangesAsync();
            return RedirectToAction("Login");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = await _ctx.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || user.Password != password)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View();
            }

            HttpContext.Session.SetString("UserId", user.Id.ToString());
            HttpContext.Session.SetString("UserRole", user.Role);
            HttpContext.Session.SetString("UserName", user.UserName);

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}