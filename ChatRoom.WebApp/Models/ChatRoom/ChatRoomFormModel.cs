using System.ComponentModel.DataAnnotations;

using static ChatRoom.Data.DataConstants;

namespace ChatRoom.WebApp.Models.ChatRoom
{
    public class ChatRoomFormModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(MaxRoomName, MinimumLength = MinRoomName,
            ErrorMessage = "Room name must be between {2} and {1} characters long.")]
        public string Name { get; set; }
    }
}
