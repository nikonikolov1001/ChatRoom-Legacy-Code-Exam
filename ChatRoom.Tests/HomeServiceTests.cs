using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class HomeServiceTests : UnitTestsBase
    {
        private IHomeService homeService;

        [SetUp]
        public void SetUp()
        {
            this.homeService = new HomeService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUserRooms_ReturnsCorrectChatRooms()
        {
            var member = await this.homeService.GetUserRoomsAsync(this.testDb.GuestUser.Id);
            var outsider = await this.homeService.GetUserRoomsAsync(this.testDb.UserMaria.Id);

            var expectedRooms = new[]
            {
                (this.testDb.LondonChatRoom.Id, this.testDb.LondonChatRoom.Name, this.testDb.GuestUser.UserName),
                (this.testDb.UniChatRoom.Id, this.testDb.UniChatRoom.Name, this.testDb.GuestUserTwo.UserName)
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(member.ChatRooms.Select(room => (room.Id, room.Name, room.Owner)), Is.EquivalentTo(expectedRooms));
                Assert.That(outsider.ChatRooms, Is.Empty);
            }
        }
    }
}
