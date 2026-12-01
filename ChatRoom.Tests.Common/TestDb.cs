using System;
using System.Threading.Tasks;

using ChatRoom.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ChatRoom.Tests.Common
{
    public class TestDb
    {
        private readonly string databaseName = $"ChatRoom-TestDb-{Guid.NewGuid():N}";
        private readonly InMemoryDatabaseRoot databaseRoot = new();

        public ChatUser GuestUser { get; private set; } = null!;

        public ChatUser GuestUserTwo { get; private set; } = null!;

        public ChatUser UserMaria { get; private set; } = null!;

        public Data.ChatRoom LondonChatRoom { get; private set; } = null!;

        public Data.ChatRoom UniChatRoom { get; private set; } = null!;

        public ApplicationDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(this.databaseName, this.databaseRoot)
                .Options;

            return new ApplicationDbContext(options);
        }

        public async Task SeedDatabaseAsync(ApplicationDbContext dbContext)
        {
            await dbContext.Database.EnsureCreatedAsync();

            this.GuestUser = CreateUser("guest");
            this.GuestUserTwo = CreateUser("guest2");
            this.UserMaria = CreateUser("maria");
            dbContext.Users.AddRange(this.GuestUser, this.GuestUserTwo, this.UserMaria);

            this.LondonChatRoom = new Data.ChatRoom { Name = "Our Journey to London", OwnerId = this.GuestUser.Id };
            this.LondonChatRoom.Members.Add(new ChatRoomUser { ChatUserId = this.GuestUser.Id });
            this.LondonChatRoom.Members.Add(new ChatRoomUser { ChatUserId = this.GuestUserTwo.Id });
            this.LondonChatRoom.Messages.Add(new Message { Content = "Hello Guest Two", OwnerId = this.GuestUser.Id });

            this.UniChatRoom = new Data.ChatRoom { Name = "Informatics University Group", OwnerId = this.GuestUserTwo.Id };
            this.UniChatRoom.Members.Add(new ChatRoomUser { ChatUserId = this.GuestUser.Id });
            this.UniChatRoom.Members.Add(new ChatRoomUser { ChatUserId = this.GuestUserTwo.Id });
            this.UniChatRoom.Messages.Add(new Message { Content = "Hello University", OwnerId = this.GuestUserTwo.Id });

            dbContext.ChatRooms.AddRange(this.LondonChatRoom, this.UniChatRoom);
            await dbContext.SaveChangesAsync();
            dbContext.ChangeTracker.Clear();
        }

        private static ChatUser CreateUser(string username)
            => new()
            {
                UserName = username,
                NormalizedUserName = username.ToUpperInvariant(),
                Email = $"{username}@example.com",
                NormalizedEmail = $"{username.ToUpperInvariant()}@EXAMPLE.COM"
            };
    }
}
