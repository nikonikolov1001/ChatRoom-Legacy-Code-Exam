using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        Task<(ServiceStatus Status, UserFormModel Form)> GetUsersToAddAsync(int roomId, string ownerId);

        Task<(ServiceStatus Status, UserFormModel Form)> GetUsersToRemoveAsync(int roomId, string ownerId);

        Task<ServiceStatus> AddUserToRoomAsync(int roomId, string ownerId, string userId);

        Task<ServiceStatus> RemoveUserFromRoomAsync(int roomId, string ownerId, string userId);
    }
}
