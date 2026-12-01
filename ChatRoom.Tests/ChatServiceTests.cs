using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            var (status, room) = await this.chatService.GetChatDetailsAsync(roomId, this.testDb.GuestUserTwo.Id);

            Assert.That(status, Is.EqualTo(ServiceStatus.Success));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(room.Id, Is.EqualTo(roomId));
                Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
                Assert.That(room.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
                Assert.That(room.Members, Is.EquivalentTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
                Assert.That(room.Messages.Select(message => message.Content), Is.EqualTo(new[] { "Hello Guest Two" }));
                Assert.That(room.Messages.Select(message => message.Owner), Is.EqualTo(new[] { this.testDb.GuestUser.UserName }));
            }
        }

        [Test]
        public async Task Test_GetChatDetails_RejectsMissingRoomAndNonMember()
        {
            string userId = this.testDb.UserMaria.Id;
            var missing = await this.chatService.GetChatDetailsAsync(int.MaxValue, userId);
            var forbidden = await this.chatService.GetChatDetailsAsync(this.testDb.LondonChatRoom.Id, userId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missing.Status, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(missing.Room, Is.Null);
                Assert.That(forbidden.Status, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(forbidden.Room, Is.Null);
            }
        }

        [Test]
        public async Task Test_GetRoomForOwner_ReturnsRoomOnlyToOwner()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            var owned = await this.chatService.GetRoomForOwnerAsync(roomId, this.testDb.GuestUser.Id);
            var denied = await this.chatService.GetRoomForOwnerAsync(roomId, this.testDb.GuestUserTwo.Id);
            var missing = await this.chatService.GetRoomForOwnerAsync(int.MaxValue, this.testDb.GuestUser.Id);

            Assert.That(owned.Status, Is.EqualTo(ServiceStatus.Success));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(owned.Room.Id, Is.EqualTo(roomId));
                Assert.That(owned.Room.Name, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(owned.Room.Owner, Is.EqualTo(this.testDb.GuestUser.UserName));
                Assert.That(denied.Status, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(denied.Room, Is.Null);
                Assert.That(missing.Status, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(missing.Room, Is.Null);
            }
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            string ownerId = this.testDb.UserMaria.Id;
            var (status, roomId) = await this.chatService.SaveChatRoomAsync("New chat room", ownerId);

            Assert.That(status, Is.EqualTo(ServiceStatus.Success));
            await using var savedData = this.testDb.CreateDbContext();
            var room = await savedData.ChatRooms.Include(room => room.Members).SingleAsync(room => room.Id == roomId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(room.Name, Is.EqualTo("New chat room"));
                Assert.That(room.OwnerId, Is.EqualTo(ownerId));
                Assert.That(room.Members.Select(member => member.ChatUserId), Is.EqualTo(new[] { ownerId }));
            }
        }

        [Test]
        public async Task Test_SaveChatRoom_RejectsUnknownOwner()
        {
            var result = await this.chatService.SaveChatRoomAsync("New chat room", "missing-user");
            int roomCount = await this.dbContext.ChatRooms.CountAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(result, Is.EqualTo((ServiceStatus.NotFound, 0)));
                Assert.That(roomCount, Is.EqualTo(2));
            }
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            ServiceStatus status = await this.chatService.DeleteChatRoomAsync(roomId, this.testDb.GuestUser.Id);
            int[] remainingRooms = await this.dbContext.ChatRooms.Select(room => room.Id).ToArrayAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(ServiceStatus.Success));
                Assert.That(remainingRooms, Is.EqualTo(new[] { this.testDb.UniChatRoom.Id }));
            }
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            ServiceStatus status = await this.chatService.EditChatRoomAsync(roomId, ownerId, "Renamed room");

            await using var savedData = this.testDb.CreateDbContext();
            var room = await savedData.ChatRooms.SingleAsync(room => room.Id == roomId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(ServiceStatus.Success));
                Assert.That(room.Name, Is.EqualTo("Renamed room"));
                Assert.That(room.OwnerId, Is.EqualTo(ownerId));
            }
        }

        [Test]
        public async Task Test_EditAndDelete_RejectNonOwnerWithoutChangingRoom()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string nonOwnerId = this.testDb.GuestUserTwo.Id;
            ServiceStatus edit = await this.chatService.EditChatRoomAsync(roomId, nonOwnerId, "Changed name");
            ServiceStatus delete = await this.chatService.DeleteChatRoomAsync(roomId, nonOwnerId);
            string roomName = await this.dbContext.ChatRooms.Where(room => room.Id == roomId)
                .Select(room => room.Name).SingleAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(edit, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(delete, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(roomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            }
        }
    }
}
