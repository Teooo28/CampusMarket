using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models
{
    public class Notification
    {
        public const int MaxMessageLength = 300;

        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        [StringLength(MaxMessageLength)]
        public string Message { get; set; } = string.Empty;

        [StringLength(200)]
        public string? LinkUrl { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Cuts a text so it always fits in the Message column (a longer text would make SaveChanges fail)
        public static string Fit(string message)
        {
            return message.Length <= MaxMessageLength
                ? message
                : message.Substring(0, MaxMessageLength - 3) + "...";
        }
    }
}