using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniversityBookingSystem.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = null!;

        [Required]
        public BookingType Type { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        // For Classroom bookings
        public int? ClassroomId { get; set; }
        [ForeignKey("ClassroomId")]
        public virtual Classroom? Classroom { get; set; }

        // DEPRECATED: Keep for backward compatibility, but use BookingCourses instead
        [Obsolete("Use BookingCourses collection instead")]
        public int? CourseId { get; set; }
        [ForeignKey("CourseId")]
        public virtual Course? Course { get; set; }

        // NEW: Many-to-many relationship with courses
        public virtual ICollection<BookingCourse> BookingCourses { get; set; } = new List<BookingCourse>();

        // For Equipment bookings
        public int? EquipmentId { get; set; }
        [ForeignKey("EquipmentId")]
        public virtual Equipment? Equipment { get; set; }

        public int? Quantity { get; set; }

        // Optional: For equipment, teacher can specify which classroom it's for
        [MaxLength(50)]
        public string? EquipmentForClassroom { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string? ApprovedByUserId { get; set; }

        public string? RejectionReason { get; set; }

        public bool EmailSent { get; set; } = false;
    }

    public enum BookingType
    {
        Classroom,
        Equipment
    }

    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Rejected,
        Cancelled
    }
}