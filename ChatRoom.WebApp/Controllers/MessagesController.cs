using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.WebApp.Claims;
using ChatRoom.WebApp.Models.Message;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private readonly IMessageService messageService;

        public MessagesController(IMessageService messageService)
        {
            this.messageService = messageService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(int chatRoomId, MessageFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                this.TempData["Error"] = this.ModelState.Values.SelectMany(entry => entry.Errors)
                    .First().ErrorMessage;
                return this.RedirectToAction(nameof(ChatRoomController.Details), "ChatRoom", new { id = chatRoomId });
            }

            ServiceStatus status = await this.messageService.SaveMessageAsync(chatRoomId, this.User.Id(), model.NewMessage);
            return status switch
            {
                ServiceStatus.NotFound => this.NotFound(),
                ServiceStatus.Forbidden => this.Unauthorized(),
                _ => this.RedirectToAction(nameof(ChatRoomController.Details), "ChatRoom", new { id = chatRoomId })
            };
        }
    }
}
