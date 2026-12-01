using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<(ServiceStatus Status, ChatRoomViewModel Room)> GetChatDetailsAsync(int roomId, string userId)
        {
            var room = await this.dbContext.ChatRooms
                .AsSplitQuery()
                .Where(room => room.Id == roomId && room.Members.Any(member => member.ChatUserId == userId))
                .Select(room => new ChatRoomViewModel
                {
                    Id = room.Id,
                    OwnerId = room.OwnerId,
                    CurrentUser = room.Members
                        .Where(member => member.ChatUserId == userId)
                        .Select(member => member.ChatUser.UserName)
                        .FirstOrDefault(),
                    Messages = room.Messages
                        .OrderBy(message => message.Id)
                        .Select(message => new MessageViewModel
                        {
                            Content = message.Content,
                            Owner = message.Owner.UserName
                        })
                        .ToList(),
                    Members = room.Members
                        .OrderBy(member => member.ChatUser.UserName)
                        .Select(member => member.ChatUser.UserName)
                        .ToList()
                })
                .SingleOrDefaultAsync();

            if (room != null)
            {
                return (ServiceStatus.Success, room);
            }

            bool exists = await this.dbContext.ChatRooms.AnyAsync(room => room.Id == roomId);
            return (exists ? ServiceStatus.Forbidden : ServiceStatus.NotFound, null);
        }

        public async Task<(ServiceStatus Status, ChatRoomModel Room)> GetRoomForOwnerAsync(int roomId, string userId)
        {
            var room = await this.dbContext.ChatRooms
                .Where(room => room.Id == roomId)
                .Select(room => new
                {
                    room.OwnerId,
                    Model = new ChatRoomModel
                    {
                        Id = room.Id,
                        Name = room.Name,
                        Owner = room.Owner.UserName
                    }
                })
                .SingleOrDefaultAsync();

            if (room == null)
            {
                return (ServiceStatus.NotFound, null);
            }

            return room.OwnerId == userId
                ? (ServiceStatus.Success, room.Model)
                : (ServiceStatus.Forbidden, null);
        }

        public async Task<(ServiceStatus Status, int RoomId)> SaveChatRoomAsync(string name, string ownerId)
        {
            string existingOwnerId = await this.dbContext.Users
                .Where(user => user.Id == ownerId)
                .Select(user => user.Id)
                .SingleOrDefaultAsync();

            if (existingOwnerId == null)
            {
                return (ServiceStatus.NotFound, 0);
            }

            var room = new Data.ChatRoom { Name = name, OwnerId = existingOwnerId };
            room.Members.Add(new ChatRoomUser { ChatUserId = existingOwnerId });

            this.dbContext.ChatRooms.Add(room);
            await this.dbContext.SaveChangesAsync();

            return (ServiceStatus.Success, room.Id);
        }

        public async Task<ServiceStatus> EditChatRoomAsync(int roomId, string userId, string name)
        {
            var (status, room) = await this.FindOwnedRoomAsync(roomId, userId);
            if (status != ServiceStatus.Success)
            {
                return status;
            }

            room.Name = name;
            await this.dbContext.SaveChangesAsync();
            return ServiceStatus.Success;
        }

        public async Task<ServiceStatus> DeleteChatRoomAsync(int roomId, string userId)
        {
            var (status, room) = await this.FindOwnedRoomAsync(roomId, userId);
            if (status != ServiceStatus.Success)
            {
                return status;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();
            return ServiceStatus.Success;
        }

        private async Task<(ServiceStatus Status, Data.ChatRoom Room)> FindOwnedRoomAsync(int roomId, string userId)
        {
            var room = await this.dbContext.ChatRooms.SingleOrDefaultAsync(room => room.Id == roomId);
            if (room == null)
            {
                return (ServiceStatus.NotFound, null);
            }

            return room.OwnerId == userId
                ? (ServiceStatus.Success, room)
                : (ServiceStatus.Forbidden, null);
        }
    }
}
