using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string senderId = this.testDb.GuestUserTwo.Id;
            const string text = "A new message";

            ServiceStatus status = await this.messageService.SaveMessageAsync(roomId, senderId, text);
            await using var savedData = this.testDb.CreateDbContext();
            var message = await savedData.Messages.SingleAsync(message => message.Content == text);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo(ServiceStatus.Success));
                Assert.That(message.ChatRoomId, Is.EqualTo(roomId));
                Assert.That(message.OwnerId, Is.EqualTo(senderId));
            }
        }

        [Test]
        public async Task Test_SaveMessage_RejectsMissingRoomAndNonMember()
        {
            int originalCount = await this.dbContext.Messages.CountAsync();
            ServiceStatus denied = await this.messageService.SaveMessageAsync(
                this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, "An outsider's message");
            ServiceStatus missing = await this.messageService.SaveMessageAsync(
                int.MaxValue, this.testDb.GuestUser.Id, "Missing room message");
            int finalCount = await this.dbContext.Messages.CountAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(denied, Is.EqualTo(ServiceStatus.Forbidden));
                Assert.That(missing, Is.EqualTo(ServiceStatus.NotFound));
                Assert.That(finalCount, Is.EqualTo(originalCount));
            }
        }
    }
}
