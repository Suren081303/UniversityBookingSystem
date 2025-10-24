using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace UniversityBookingSystem.Models
{
    public class Classroom
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string RoomNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Building { get; set; } = string.Empty;

        [Required]
        [Range(1, 500)]
        public int Capacity { get; set; }

        public bool IsActive { get; set; } = true;

        [MaxLength(500)]
        public string? AdditionalNotes { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public virtual ICollection<ClassroomEquipment> Equipments { get; set; } = new List<ClassroomEquipment>();
        public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}