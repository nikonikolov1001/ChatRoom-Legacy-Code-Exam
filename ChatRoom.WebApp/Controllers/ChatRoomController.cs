using System;
using System.Threading.Tasks;

using ChatRoom.Services.Contracts;
using ChatRoom.WebApp.Claims;
using ChatRoom.WebApp.Models.ChatRoom;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatRoom.WebApp.Controllers
{
    [Authorize]
    public class ChatRoomController : Controller
    {
        private readonly IChatService chatService;
        private readonly IUserService userService;

        public ChatRoomController(IChatService chatService, IUserService userService)
        {
            this.chatService = chatService;
            this.userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var (status, room) = await this.chatService.GetChatDetailsAsync(id, this.User.Id());
            return status == ServiceStatus.Success ? this.View(room) : this.GetErrorResponse(status);
        }

        [HttpGet]
        public IActionResult Create()
            => this.View(new ChatRoomFormModel());

        [HttpPost]
        public async Task<IActionResult> Create(ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(model);
            }

            var (status, _) = await this.chatService.SaveChatRoomAsync(model.Name, this.User.Id());
            return status == ServiceStatus.Success
                ? this.RedirectToAction(nameof(HomeController.Index), "Home")
                : this.GetErrorResponse(status);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (status, room) = await this.chatService.GetRoomForOwnerAsync(id, this.User.Id());
            return status == ServiceStatus.Success
                ? this.View(new ChatRoomFormModel { Id = room.Id, Name = room.Name })
                : this.GetErrorResponse(status);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, ChatRoomFormModel model)
        {
            if (!this.ModelState.IsValid)
            {
                var (roomStatus, _) = await this.chatService.GetRoomForOwnerAsync(id, this.User.Id());
                if (roomStatus != ServiceStatus.Success)
                {
                    return this.GetErrorResponse(roomStatus);
                }

                model.Id = id;
                return this.View(model);
            }

            ServiceStatus status = await this.chatService.EditChatRoomAsync(id, this.User.Id(), model.Name);
            return status == ServiceStatus.Success
                ? this.RedirectToAction(nameof(HomeController.Index), "Home")
                : this.GetErrorResponse(status);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var (status, room) = await this.chatService.GetRoomForOwnerAsync(id, this.User.Id());
            return status == ServiceStatus.Success ? this.View(room) : this.GetErrorResponse(status);
        }

        [HttpPost, ActionName(nameof(Delete))]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            ServiceStatus status = await this.chatService.DeleteChatRoomAsync(id, this.User.Id());
            return status == ServiceStatus.Success
                ? this.RedirectToAction(nameof(HomeController.Index), "Home")
                : this.GetErrorResponse(status);
        }

        [HttpGet]
        public async Task<IActionResult> AddUser(int chatRoomId)
        {
            var (status, form) = await this.userService.GetUsersToAddAsync(chatRoomId, this.User.Id());
            return status == ServiceStatus.Success ? this.View(form) : this.GetErrorResponse(status);
        }

        [HttpPost]
        public async Task<IActionResult> AddUser(int chatRoomId, [FromForm] string userId)
        {
            if (!this.ModelState.IsValid || string.IsNullOrWhiteSpace(userId))
            {
                return this.BadRequest();
            }

            ServiceStatus status = await this.userService.AddUserToRoomAsync(chatRoomId, this.User.Id(), userId);
            return status == ServiceStatus.Success
                ? this.RedirectToAction(nameof(Details), new { id = chatRoomId })
                : this.GetErrorResponse(status);
        }

        [HttpGet]
        public async Task<IActionResult> RemoveUser(int chatRoomId)
        {
            var (status, form) = await this.userService.GetUsersToRemoveAsync(chatRoomId, this.User.Id());
            return status == ServiceStatus.Success ? this.View(form) : this.GetErrorResponse(status);
        }

        [HttpPost]
        public async Task<IActionResult> RemoveUser(int chatRoomId, [FromForm] string userId)
        {
            if (!this.ModelState.IsValid || string.IsNullOrWhiteSpace(userId))
            {
                return this.BadRequest();
            }

            ServiceStatus status = await this.userService.RemoveUserFromRoomAsync(chatRoomId, this.User.Id(), userId);
            return status == ServiceStatus.Success
                ? this.RedirectToAction(nameof(Details), new { id = chatRoomId })
                : this.GetErrorResponse(status);
        }

        private IActionResult GetErrorResponse(ServiceStatus status)
            => status switch
            {
                ServiceStatus.NotFound => this.NotFound(),
                ServiceStatus.Forbidden => this.Unauthorized(),
                ServiceStatus.AlreadyMember => this.Conflict("The user is already a room member."),
                ServiceStatus.OwnerCannotBeRemoved => this.Conflict("The room owner must remain a member."),
                _ => throw new ArgumentOutOfRangeException(nameof(status))
            };
    }
}
