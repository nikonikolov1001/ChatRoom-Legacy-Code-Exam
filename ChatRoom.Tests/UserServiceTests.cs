using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            await this.AddMariaToOtherRoomAsync();
            var (status, form) = await this.userService.GetUsersToAddAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.GuestUser.Id);

            Assert.That(status, Is.EqualTo(ServiceStatus.Success));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(form.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
                Assert.That(form.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
                Assert.That(form.Users.Select(user => (user.Id, user.UserName)),
                    Is.EqualTo(new[] { (this.testDb.UserMaria.Id, this.testDb.UserMaria.UserName) }));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string addedUserId = this.testDb.UserMaria.Id;

            ServiceStatus status = await this.userService.AddUserToRoomAsync(roomId, ownerId, addedUserId);
            var (_, addForm) = await this.userService.GetUsersToAddAsync(roomId, ownerId);
            var (_, removeForm) = await this.userService.GetUsersToRemoveAsync(roomId, ownerId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(ServiceStatus.Success));
                Assert.That(addForm.Users, Is.Empty);
                Assert.That(removeForm.Users.Select(user => user.Id), Does.Contain(addedUserId));
            }
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            await this.AddMariaToOtherRoomAsync();
            int roomId = this.testDb.LondonChatRoom.Id;
            var (status, form) = await this.userService.GetUsersToRemoveAsync(roomId, this.testDb.GuestUser.Id);

            Assert.That(status, Is.EqualTo(ServiceStatus.Success));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(form.Id, Is.EqualTo(roomId));
                Assert.That(form.Users.Select(user => (user.Id, user.UserName)),
                    Is.EqualTo(new[] { (this.testDb.GuestUserTwo.Id, this.testDb.GuestUserTwo.UserName) }));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string removedUserId = this.testDb.GuestUserTwo.Id;

            ServiceStatus status = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, removedUserId);
            var (_, addForm) = await this.userService.GetUsersToAddAsync(roomId, ownerId);
            var (_, removeForm) = await this.userService.GetUsersToRemoveAsync(roomId, ownerId);
            int[] remainingRooms = await this.dbContext.ChatRoomsUsers.Where(member => member.ChatUserId == removedUserId)
                .Select(member => member.ChatRoomId).ToArrayAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(ServiceStatus.Success));
                Assert.That(addForm.Users.Select(user => user.Id), Does.Contain(removedUserId));
                Assert.That(removeForm.Users, Is.Empty);
                Assert.That(remainingRooms, Is.EqualTo(new[] { this.testDb.UniChatRoom.Id }));
            }
        }

        [Test]
        public async Task Test_AddUserToRoom_RejectsDuplicateMembership()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string userId = this.testDb.UserMaria.Id;

            ServiceStatus firstAttempt = await this.userService.AddUserToRoomAsync(roomId, ownerId, userId);
            ServiceStatus retry = await this.userService.AddUserToRoomAsync(roomId, ownerId, userId);
            int count = await this.dbContext.ChatRoomsUsers.CountAsync(
                member => member.ChatRoomId == roomId && member.ChatUserId == userId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstAttempt, Is.EqualTo(ServiceStatus.Success));
                Assert.That(retry, Is.EqualTo(ServiceStatus.AlreadyMember));
                Assert.That(count, Is.EqualTo(1));
            }
        }

        [Test]
        public async Task Test_MembershipOperations_RejectMissingRoom()
        {
            const int missingRoomId = int.MaxValue;
            string ownerId = this.testDb.GuestUser.Id;
            string userId = this.testDb.GuestUserTwo.Id;
            var addList = await this.userService.GetUsersToAddAsync(missingRoomId, ownerId);
            var removeList = await this.userService.GetUsersToRemoveAsync(missingRoomId, ownerId);
            ServiceStatus add = await this.userService.AddUserToRoomAsync(missingRoomId, ownerId, userId);
            ServiceStatus remove = await this.userService.RemoveUserFromRoomAsync(missingRoomId, ownerId, userId);
            bool orphan = await this.dbContext.ChatRoomsUsers.AnyAsync(member => member.ChatRoomId == missingRoomId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(addList.Status, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(removeList.Status, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(add, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(remove, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(orphan, Is.False);
            }
        }

        [Test]
        public async Task Test_MembershipOperations_RejectMissingUserAndRemovalOfNonMember()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            const string missingUser = "missing-user";
            ServiceStatus add = await this.userService.AddUserToRoomAsync(roomId, ownerId, missingUser);
            ServiceStatus removeMissing = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, missingUser);
            ServiceStatus removeNonMember = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, this.testDb.UserMaria.Id);
            int count = await this.dbContext.ChatRoomsUsers.CountAsync(member => member.ChatRoomId == roomId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(add, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(removeMissing, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(removeNonMember, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(count, Is.EqualTo(2));
            }
        }

        [Test]
        public async Task Test_MembershipOperations_RejectNonOwner()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string nonOwnerId = this.testDb.GuestUserTwo.Id;
            var addList = await this.userService.GetUsersToAddAsync(roomId, nonOwnerId);
            var removeList = await this.userService.GetUsersToRemoveAsync(roomId, nonOwnerId);
            ServiceStatus add = await this.userService.AddUserToRoomAsync(roomId, nonOwnerId, this.testDb.UserMaria.Id);
            ServiceStatus remove = await this.userService.RemoveUserFromRoomAsync(roomId, nonOwnerId, nonOwnerId);
            string[] members = await this.dbContext.ChatRoomsUsers.Where(member => member.ChatRoomId == roomId)
                .Select(member => member.ChatUserId).ToArrayAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(addList.Status, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(addList.Form, Is.Null);
                Assert.That(removeList.Status, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(removeList.Form, Is.Null);
                Assert.That(add, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(remove, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(members, Is.EquivalentTo(new[] { this.testDb.GuestUser.Id, nonOwnerId }));
            }
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_KeepsOwnerAsMember()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;

            ServiceStatus status = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId);
            bool ownerIsMember = await this.dbContext.ChatRoomsUsers.AnyAsync(
                member => member.ChatRoomId == roomId && member.ChatUserId == ownerId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(ServiceStatus.OwnerCannotBeRemoved));
                Assert.That(ownerIsMember, Is.True);
            }
        }

        private async Task AddMariaToOtherRoomAsync()
        {
            this.dbContext.ChatRoomsUsers.Add(new ChatRoomUser
            {
                ChatRoomId = this.testDb.UniChatRoom.Id,
                ChatUserId = this.testDb.UserMaria.Id
            });

            await this.dbContext.SaveChangesAsync();
        }
    }
}
