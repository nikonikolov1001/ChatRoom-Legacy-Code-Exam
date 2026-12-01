using System.Threading.Tasks;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        Task<ServiceStatus> SaveMessageAsync(int roomId, string userId, string content);
    }
}
