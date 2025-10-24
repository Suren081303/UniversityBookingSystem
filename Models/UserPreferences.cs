using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniversityBookingSystem.Models
{
    public class UserPreferences
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        [Required]
        [MaxLength(10)]
        public string Theme { get; set; } = "light"; // "light" or "dark"

        [Required]
        [MaxLength(10)]
        public string Language { get; set; } = "en"; // "en", "ru", "hy"

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}