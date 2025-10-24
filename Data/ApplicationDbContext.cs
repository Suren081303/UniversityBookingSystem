using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;
using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Booking> Bookings { get; set; }
        public DbSet<Classroom> Classrooms { get; set; }
        public DbSet<Equipment> Equipment { get; set; }
        public DbSet<ClassSchedule> ClassSchedules { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseStudent> CourseStudents { get; set; }
        public DbSet<UserPreferences> UserPreferences { get; set; }
        public DbSet<ClassroomEquipment> ClassroomEquipments { get; set; }
        public DbSet<BookingCourse> BookingCourses { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Classroom
            modelBuilder.Entity<Classroom>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.HasIndex(c => new { c.Building, c.RoomNumber }).IsUnique();

                entity.HasMany(c => c.Equipments)
                    .WithOne(e => e.Classroom)
                    .HasForeignKey(e => e.ClassroomId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure ClassroomEquipment
            modelBuilder.Entity<ClassroomEquipment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => new { e.ClassroomId, e.EquipmentName });
            });

            // Configure Booking
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasKey(b => b.Id);

                entity.HasOne(b => b.Classroom)
                    .WithMany(c => c.Bookings)
                    .HasForeignKey(b => b.ClassroomId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.Equipment)
                    .WithMany(e => e.Bookings)
                    .HasForeignKey(b => b.EquipmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(b => b.User)
                    .WithMany()
                    .HasForeignKey(b => b.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure BookingCourse many-to-many
            modelBuilder.Entity<BookingCourse>(entity =>
            {
                entity.HasKey(bc => bc.Id);

                entity.HasOne(bc => bc.Booking)
                    .WithMany(b => b.BookingCourses)
                    .HasForeignKey(bc => bc.BookingId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(bc => bc.Course)
                    .WithMany(c => c.BookingCourses)
                    .HasForeignKey(bc => bc.CourseId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(bc => new { bc.BookingId, bc.CourseId }).IsUnique();
            });

            // Configure Course
            modelBuilder.Entity<Course>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.HasIndex(c => c.CourseCode).IsUnique();

                entity.HasOne(c => c.Instructor)
                    .WithMany()
                    .HasForeignKey(c => c.InstructorId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Configure CourseStudent
            modelBuilder.Entity<CourseStudent>(entity =>
            {
                entity.HasKey(cs => cs.Id);
                entity.HasIndex(cs => new { cs.CourseId, cs.StudentEmail }).IsUnique();

                entity.HasOne(cs => cs.Course)
                    .WithMany(c => c.CourseStudents)
                    .HasForeignKey(cs => cs.CourseId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}