using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniversityBookingSystem.Models
{
    public class Course
    {
        [NotMapped]
        public int StudentCount { get; set; }

        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string CourseName { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [Required]
        public string InstructorId { get; set; } = string.Empty;

        [ForeignKey("InstructorId")]
        public virtual ApplicationUser Instructor { get; set; } = null!;

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<CourseStudent> CourseStudents { get; set; } = new List<CourseStudent>();

        // DEPRECATED: Keep for backward compatibility
        [Obsolete("Use BookingCourses instead")]
        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

        // NEW: Many-to-many relationship with bookings
        public virtual ICollection<BookingCourse> BookingCourses { get; set; } = new List<BookingCourse>();
    }

    public class CourseStudent
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }

        [ForeignKey("CourseId")]
        public virtual Course Course { get; set; } = null!;

        [Required]
        [EmailAddress]
        public string StudentEmail { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string StudentName { get; set; } = string.Empty;

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    }
}