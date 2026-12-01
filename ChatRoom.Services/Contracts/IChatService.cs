using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        Task<(ServiceStatus Status, ChatRoomViewModel Room)> GetChatDetailsAsync(int roomId, string userId);

        Task<(ServiceStatus Status, ChatRoomModel Room)> GetRoomForOwnerAsync(int roomId, string userId);

        Task<(ServiceStatus Status, int RoomId)> SaveChatRoomAsync(string name, string ownerId);

        Task<ServiceStatus> EditChatRoomAsync(int roomId, string userId, string name);

        Task<ServiceStatus> DeleteChatRoomAsync(int roomId, string userId);
    }
}
