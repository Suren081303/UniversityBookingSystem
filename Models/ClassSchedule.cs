using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UniversityBookingSystem.Models
{
    public class ClassSchedule
    {
        public int Id { get; set; }

        [Required]
        public int ClassroomId { get; set; }

        [ForeignKey("ClassroomId")]
        public virtual Classroom Classroom { get; set; } = null!;

        [Required]
        [MaxLength(100)]
        public string CourseName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string CourseCode { get; set; } = string.Empty;

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [MaxLength(100)]
        public string? InstructorName { get; set; }

        public DateTime SemesterStartDate { get; set; }
        public DateTime SemesterEndDate { get; set; }

        public bool IsActive { get; set; } = true;
    }
}