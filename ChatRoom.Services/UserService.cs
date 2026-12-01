using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public Task<(ServiceStatus Status, UserFormModel Form)> GetUsersToAddAsync(int roomId, string ownerId)
            => this.GetCandidatesAsync(roomId, ownerId, membersOnly: false);

        public Task<(ServiceStatus Status, UserFormModel Form)> GetUsersToRemoveAsync(int roomId, string ownerId)
            => this.GetCandidatesAsync(roomId, ownerId, membersOnly: true);

        public async Task<ServiceStatus> AddUserToRoomAsync(int roomId, string ownerId, string userId)
        {
            var (status, _) = await this.FindOwnedRoomAsync(roomId, ownerId);
            if (status != ServiceStatus.Success)
            {
                return status;
            }

            string existingUserId = await this.dbContext.Users
                .Where(user => user.Id == userId)
                .Select(user => user.Id)
                .SingleOrDefaultAsync();

            if (existingUserId == null)
            {
                return ServiceStatus.NotFound;
            }

            var memberships = this.dbContext.ChatRoomsUsers
                .Where(member => member.ChatRoomId == roomId && member.ChatUserId == existingUserId);

            if (await memberships.AnyAsync())
            {
                return ServiceStatus.AlreadyMember;
            }

            var membership = new ChatRoomUser { ChatRoomId = roomId, ChatUserId = existingUserId };
            this.dbContext.ChatRoomsUsers.Add(membership);

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // A concurrent request can win the insert after the membership check.
                this.dbContext.Entry(membership).State = EntityState.Detached;

                if (await memberships.AnyAsync())
                {
                    return ServiceStatus.AlreadyMember;
                }

                bool roomExists = await this.dbContext.ChatRooms.AnyAsync(room => room.Id == roomId);
                bool userExists = await this.dbContext.Users.AnyAsync(user => user.Id == existingUserId);

                if (!roomExists || !userExists)
                {
                    return ServiceStatus.NotFound;
                }

                throw;
            }

            return ServiceStatus.Success;
        }

        public async Task<ServiceStatus> RemoveUserFromRoomAsync(int roomId, string ownerId, string userId)
        {
            var (status, room) = await this.FindOwnedRoomAsync(roomId, ownerId);
            if (status != ServiceStatus.Success)
            {
                return status;
            }

            var membership = await this.dbContext.ChatRoomsUsers.SingleOrDefaultAsync(
                member => member.ChatRoomId == roomId && member.ChatUserId == userId);

            if (membership == null)
            {
                return ServiceStatus.NotFound;
            }

            if (membership.ChatUserId == room.OwnerId)
            {
                return ServiceStatus.OwnerCannotBeRemoved;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);

            try
            {
                await this.dbContext.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                this.dbContext.Entry(membership).State = EntityState.Detached;
                return ServiceStatus.NotFound;
            }

            return ServiceStatus.Success;
        }

        private async Task<(ServiceStatus Status, UserFormModel Form)> GetCandidatesAsync(
            int roomId, string ownerId, bool membersOnly)
        {
            var (status, room) = await this.FindOwnedRoomAsync(roomId, ownerId);
            if (status != ServiceStatus.Success)
            {
                return (status, null);
            }

            var users = await this.dbContext.Users
                .Where(user => user.IsMemberOf.Any(member => member.ChatRoomId == roomId) == membersOnly
                    && (!membersOnly || user.Id != room.OwnerId))
                .OrderBy(user => user.UserName)
                .Select(user => new UserOption(user.Id, user.UserName))
                .ToListAsync();

            return (ServiceStatus.Success, new UserFormModel { Id = room.Id, RoomName = room.Name, Users = users });
        }

        private async Task<(ServiceStatus Status, Data.ChatRoom Room)> FindOwnedRoomAsync(int roomId, string ownerId)
        {
            var room = await this.dbContext.ChatRooms.AsNoTracking().SingleOrDefaultAsync(room => room.Id == roomId);
            if (room == null)
            {
                return (ServiceStatus.NotFound, null);
            }

            return room.OwnerId == ownerId
                ? (ServiceStatus.Success, room)
                : (ServiceStatus.Forbidden, null);
        }
    }
}
