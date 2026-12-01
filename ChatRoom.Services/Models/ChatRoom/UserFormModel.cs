using System;
using System.Collections.Generic;

namespace ChatRoom.Services.Models.ChatRoom
{
    public class UserFormModel
    {
        public int Id { get; init; }

        public string RoomName { get; init; }

        public IReadOnlyList<UserOption> Users { get; init; } = Array.Empty<UserOption>();
    }

    public sealed record UserOption(string Id, string UserName);
}
