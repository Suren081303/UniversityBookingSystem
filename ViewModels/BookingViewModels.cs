using System.ComponentModel.DataAnnotations;
using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.ViewModels
{
    public class CreateBookingViewModel
    {
        [Required]
        public BookingType Type { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        // For Classroom bookings
        public int? ClassroomId { get; set; }

        // DEPRECATED: Single course (kept for backward compatibility)
        [Obsolete("Use CourseIds instead")]
        public int? CourseId { get; set; }

        // NEW: Multiple courses support
        public List<int>? CourseIds { get; set; }

        // For Equipment bookings
        public int? EquipmentId { get; set; }
        public int? Quantity { get; set; }
        public string? EquipmentForClassroom { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }
    }
}