using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<ServiceStatus> SaveMessageAsync(int roomId, string userId, string content)
        {
            var room = await this.dbContext.ChatRooms
                .Where(room => room.Id == roomId)
                .Select(room => new
                {
                    SenderId = room.Members
                        .Where(member => member.ChatUserId == userId)
                        .Select(member => member.ChatUserId)
                        .FirstOrDefault()
                })
                .SingleOrDefaultAsync();

            if (room == null)
            {
                return ServiceStatus.NotFound;
            }

            if (room.SenderId == null)
            {
                return ServiceStatus.Forbidden;
            }

            this.dbContext.Messages.Add(new Message
            {
                Content = content,
                ChatRoomId = roomId,
                OwnerId = room.SenderId
            });

            await this.dbContext.SaveChangesAsync();
            return ServiceStatus.Success;
        }
    }
}
