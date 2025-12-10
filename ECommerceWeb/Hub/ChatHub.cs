using Microsoft.AspNetCore.SignalR;
using ECommerceWeb.Models;
using System;
using System.Threading.Tasks;

namespace ECommerceWeb.Hubs
{
    public class ChatHub : Hub
    {
        private readonly EcommerceDbContext _ctx;
        public ChatHub(EcommerceDbContext ctx) => _ctx = ctx;

        public override async Task OnConnectedAsync()
        {
            var userId = Context.GetHttpContext()?.Session.GetString("UserId");
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, userId);
            }
            await base.OnConnectedAsync();
        }

        public async Task SendMessage(Guid receiverId, string message, int? productId)
        {
            var httpContext = Context.GetHttpContext();
            var userIdStr = httpContext?.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var senderId))
                throw new HubException("Bạn chưa đăng nhập.");

            if (string.IsNullOrWhiteSpace(message))
                throw new HubException("Tin nhắn rỗng không được gửi.");

            var sender = await _ctx.Users.FindAsync(senderId);
            if (sender == null)
                throw new HubException("Người gửi không tồn tại.");

            var receiver = await _ctx.Users.FindAsync(receiverId);
            if (receiver == null)
                throw new HubException("Người nhận không tồn tại.");

            var chatMsg = new ChatMessage
            {
                SenderId = senderId,
                ReceiverId = receiverId,
                Message = message,
                ProductId = productId,
                Timestamp = DateTime.UtcNow
            };

            _ctx.ChatMessages.Add(chatMsg);
            await _ctx.SaveChangesAsync();

            string senderName = sender.UserName;

            await Clients.Group(receiverId.ToString()).SendAsync("ReceiveMessage", senderId.ToString(), senderName, message, productId, chatMsg.Timestamp);

            await Clients.Caller.SendAsync("ReceiveMessage", senderId.ToString(), senderName, message, productId, chatMsg.Timestamp);
        }

    }
}