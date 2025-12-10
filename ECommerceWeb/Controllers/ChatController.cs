using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerceWeb.Models;

namespace ECommerceWeb.Controllers
{
    public class ChatController : Controller
    {
        private readonly EcommerceDbContext _ctx;
        public ChatController(EcommerceDbContext ctx) => _ctx = ctx;

        private Guid? UserId => Guid.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : null;

        public async Task<IActionResult> Index()
        {
            if (!UserId.HasValue) return RedirectToAction("Login", "Account");

            var conv = await _ctx.ChatMessages
                .Where(c => c.SenderId == UserId || c.ReceiverId == UserId)
                .Include(c => c.Sender)
                .Include(c => c.Receiver)
                .GroupBy(c => new { ProductId = c.ProductId, OtherId = c.SenderId == UserId ? c.ReceiverId : c.SenderId })
                .Select(g => g.OrderByDescending(c => c.Timestamp).First())
                .ToListAsync();

            return View(conv);
        }

        public async Task<IActionResult> Conversation(Guid receiverId, int? productId)
        {
            if (!UserId.HasValue) return RedirectToAction("Login", "Account");

            var receiver = await _ctx.Users.FindAsync(receiverId);
            if (receiver == null) return NotFound();

            ViewBag.ReceiverId = receiverId;
            ViewBag.ReceiverName = receiver.UserName;
            ViewBag.ProductId = productId;

            var msgs = await _ctx.ChatMessages
                .Include(c => c.Sender)
                .Include(c => c.Receiver)
                .Where(c => (c.SenderId == UserId && c.ReceiverId == receiverId) ||
                            (c.SenderId == receiverId && c.ReceiverId == UserId))
                .Where(c => c.ProductId == productId || productId == null)
                .OrderBy(c => c.Timestamp)
                .ToListAsync();

            return View(msgs);
        }
    }
}
