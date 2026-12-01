using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Data
{
    public class ApplicationDbContext : IdentityDbContext<ChatUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<ChatRoom> ChatRooms => Set<ChatRoom>();
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<ChatRoomUser> ChatRoomsUsers => Set<ChatRoomUser>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ChatRoomUser>()
                .HasKey(member => new { member.ChatRoomId, member.ChatUserId });

            builder.Entity<ChatRoom>()
                .HasOne(room => room.Owner)
                .WithMany(user => user.IsOwnerOf)
                .HasForeignKey(room => room.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Message>()
                .HasOne(message => message.ChatRoom)
                .WithMany(room => room.Messages)
                .HasForeignKey(message => message.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
