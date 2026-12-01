using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Data
{
    public static class ChatRoomSeed
    {
        public static async Task SeedDatabaseAsync(ApplicationDbContext dbContext, CancellationToken cancellationToken)
        {
            if (await dbContext.Users.AnyAsync(cancellationToken))
            {
                return;
            }

            var hasher = new PasswordHasher<ChatUser>();
            ChatUser guest = CreateDemoUser("guest", hasher);
            ChatUser guestTwo = CreateDemoUser("guest2", hasher);
            ChatUser maria = CreateDemoUser("maria", hasher);

            var london = new ChatRoom { Name = "Our Journey to London", Owner = guest, OwnerId = guest.Id };
            london.Members.Add(new ChatRoomUser { ChatUser = guest });
            london.Members.Add(new ChatRoomUser { ChatUser = guestTwo });
            london.Messages.Add(new Message { Content = "Hello Guest Two", Owner = guest });
            london.Messages.Add(new Message { Content = "Hello Guest!", Owner = guestTwo });

            var university = new ChatRoom { Name = "Informatics University Group", Owner = guestTwo, OwnerId = guestTwo.Id };
            university.Members.Add(new ChatRoomUser { ChatUser = guest });
            university.Members.Add(new ChatRoomUser { ChatUser = guestTwo });
            university.Messages.Add(new Message { Content = "We need to finish building this app!", Owner = guest });

            dbContext.Users.AddRange(guest, guestTwo, maria);
            dbContext.ChatRooms.AddRange(london, university);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        private static ChatUser CreateDemoUser(string username, PasswordHasher<ChatUser> hasher)
        {
            var user = new ChatUser
            {
                UserName = username,
                NormalizedUserName = username.ToUpperInvariant(),
                Email = $"{username}@mail.com",
                NormalizedEmail = $"{username.ToUpperInvariant()}@MAIL.COM"
            };
            user.PasswordHash = hasher.HashPassword(user, username);
            return user;
        }
    }
}
