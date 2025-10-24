using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniversityBookingSystem.Models
{
    public class ClassroomEquipment
    {
        public int Id { get; set; }

        [Required]
        public int ClassroomId { get; set; }

        [ForeignKey("ClassroomId")]
        public virtual Classroom Classroom { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string EquipmentName { get; set; } = string.Empty;

        [Required]
        [Range(1, 100)]
        public int Quantity { get; set; }

        public bool IsWorking { get; set; } = true;

        [MaxLength(200)]
        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }

    // Enum for standard equipment types
    public static class EquipmentTypes
    {
        public const string Projector = "Projector";
        public const string SmartBoard = "Smart Board";
        public const string Whiteboard = "Whiteboard";
        public const string AirConditioning = "Air Conditioning";
        public const string Computer = "Computer";
        public const string Speaker = "Speaker";
        public const string Microphone = "Microphone";
        public const string Camera = "Camera";
        public const string Screen = "Screen";
        public const string TV = "TV";
    }
}