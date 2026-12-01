using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Home;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class HomeService : IHomeService
    {
        private readonly ApplicationDbContext dbContext;

        public HomeService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<HomeViewModel> GetUserRoomsAsync(string userId)
        {
            var rooms = await this.dbContext.ChatRooms
                .Where(room => room.Members.Any(member => member.ChatUserId == userId))
                .OrderBy(room => room.Id)
                .Select(room => new ChatRoomModel
                {
                    Id = room.Id,
                    Name = room.Name,
                    Owner = room.Owner.UserName
                })
                .ToListAsync();

            return new HomeViewModel { ChatRooms = rooms };
        }
    }
}
