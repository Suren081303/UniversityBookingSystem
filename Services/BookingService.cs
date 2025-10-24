using Microsoft.EntityFrameworkCore;
using UniversityBookingSystem.Data;
using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Services
{
    

    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public BookingService(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<bool> CheckClassroomAvailability(int classroomId, DateTime date, TimeSpan startTime, TimeSpan endTime, int? excludeBookingId = null)
        {
            var conflictingBooking = await _context.Bookings
                .Where(b => b.ClassroomId == classroomId
                    && b.Date == date
                    && b.Status != BookingStatus.Rejected
                    && b.Status != BookingStatus.Cancelled
                    && (excludeBookingId == null || b.Id != excludeBookingId)
                    && ((b.StartTime < endTime && b.EndTime > startTime)))
                .AnyAsync();

            return !conflictingBooking;
        }

        public async Task<bool> CheckEquipmentAvailability(int equipmentId, int quantity, DateTime date, TimeSpan startTime, TimeSpan endTime)
        {
            var availableQuantity = await GetAvailableEquipmentQuantity(equipmentId, date, startTime, endTime);
            return availableQuantity >= quantity;
        }

        public async Task<bool> CheckTeacherAvailability(string userId, DateTime date, TimeSpan startTime, TimeSpan endTime, int? excludeBookingId = null)
        {
            var conflictingBooking = await _context.Bookings
                .Where(b => b.UserId == userId
                    && b.Date == date
                    && b.Status != BookingStatus.Rejected
                    && b.Status != BookingStatus.Cancelled
                    && (excludeBookingId == null || b.Id != excludeBookingId)
                    && ((b.StartTime < endTime && b.EndTime > startTime)))
                .AnyAsync();

            return !conflictingBooking;
        }

        public async Task<List<Classroom>> GetAvailableClassrooms(
            DateTime date,
            TimeSpan startTime,
            TimeSpan endTime,
            int? minCapacity,
            string? equipmentName,
            int? equipmentQuantity,
            string? building)
        {
            // Start with all active classrooms
            var query = _context.Classrooms
                .Include(c => c.Equipments.Where(e => e.IsWorking))
                .Where(c => c.IsActive)
                .AsQueryable();

            // Filter by building
            if (!string.IsNullOrWhiteSpace(building))
            {
                query = query.Where(c => c.Building == building);
            }

            // Filter by capacity
            if (minCapacity.HasValue && minCapacity.Value > 0)
            {
                query = query.Where(c => c.Capacity >= minCapacity.Value);
            }

            // Filter by equipment
            if (!string.IsNullOrWhiteSpace(equipmentName))
            {
                query = query.Where(c => c.Equipments.Any(e =>
                    e.EquipmentName == equipmentName &&
                    e.IsWorking &&
                    (!equipmentQuantity.HasValue || e.Quantity >= equipmentQuantity.Value)));
            }

            var allClassrooms = await query.ToListAsync();

            // Filter out classrooms that are already booked
            var availableClassrooms = new List<Classroom>();
            foreach (var classroom in allClassrooms)
            {
                var isAvailable = await CheckClassroomAvailability(classroom.Id, date, startTime, endTime);
                if (isAvailable)
                {
                    availableClassrooms.Add(classroom);
                }
            }

            return availableClassrooms.OrderBy(c => c.Building).ThenBy(c => c.RoomNumber).ToList();
        }

        public async Task<int> GetAvailableEquipmentQuantity(int equipmentId, DateTime date, TimeSpan startTime, TimeSpan endTime)
        {
            var equipment = await _context.Equipment.FindAsync(equipmentId);
            if (equipment == null)
            {
                return 0;
            }

            var bookedQuantity = await _context.Bookings
                .Where(b => b.EquipmentId == equipmentId
                    && b.Date == date
                    && b.Status != BookingStatus.Rejected
                    && b.Status != BookingStatus.Cancelled
                    && ((b.StartTime < endTime && b.EndTime > startTime)))
                .SumAsync(b => b.Quantity ?? 0);

            return equipment.TotalQuantity - bookedQuantity;
        }

        public async Task<bool> ApproveBooking(int bookingId, string approvedByUserId)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Classroom)
                    .ThenInclude(c => c.Equipments)
                .Include(b => b.Equipment)
                .Include(b => b.Course)
                    .ThenInclude(c => c.CourseStudents)
                .Include(b => b.BookingCourses)
                    .ThenInclude(bc => bc.Course)
                        .ThenInclude(c => c.CourseStudents)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null || booking.Status != BookingStatus.Pending)
            {
                return false;
            }

            booking.Status = BookingStatus.Confirmed;
            booking.ApprovedByUserId = approvedByUserId;
            booking.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();

                // Send notification to teacher
                await SendTeacherNotification(booking, isApproved: true);

                // Send notifications to students
                if (booking.Type == BookingType.Classroom)
                {
                    var allStudents = new List<CourseStudent>();

                    if (booking.BookingCourses != null && booking.BookingCourses.Any())
                    {
                        foreach (var bookingCourse in booking.BookingCourses)
                        {
                            if (bookingCourse.Course?.CourseStudents != null)
                            {
                                allStudents.AddRange(bookingCourse.Course.CourseStudents);
                            }
                        }
                    }
                    else if (booking.Course?.CourseStudents != null)
                    {
                        allStudents.AddRange(booking.Course.CourseStudents);
                    }

                    if (allStudents.Any())
                    {
                        await SendStudentNotifications(booking, allStudents);
                        booking.EmailSent = true;
                        await _context.SaveChangesAsync();
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error approving booking: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RejectBooking(int bookingId, string rejectedByUserId, string reason)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null || booking.Status != BookingStatus.Pending)
            {
                return false;
            }

            booking.Status = BookingStatus.Rejected;
            booking.ApprovedByUserId = rejectedByUserId;
            booking.RejectionReason = reason;
            booking.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _context.SaveChangesAsync();
                await SendTeacherNotification(booking, isApproved: false);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error rejecting booking: {ex.Message}");
                return false;
            }
        }

        private async Task SendTeacherNotification(Booking booking, bool isApproved)
        {
            var status = isApproved ? "Approved" : "Rejected";
            var subject = $"Booking Request {status} - {booking.Date:MMM dd, yyyy}";
            var bookingType = booking.Type == BookingType.Classroom ? "Classroom" : "Equipment";

            var courseInfo = string.Empty;
            if (booking.BookingCourses != null && booking.BookingCourses.Any())
            {
                var courseNames = string.Join(", ", booking.BookingCourses.Select(bc => bc.Course.CourseName));
                var totalStudents = booking.BookingCourses.Sum(bc => bc.Course.CourseStudents?.Count ?? 0);
                courseInfo = $@"
                    <li><strong>Course(s):</strong> {courseNames}</li>
                    <li><strong>Total Students:</strong> {totalStudents}</li>
                ";
            }
            else if (booking.Course != null)
            {
                courseInfo = $@"
                    <li><strong>Course:</strong> {booking.Course.CourseName}</li>
                    <li><strong>Students:</strong> {booking.Course.CourseStudents?.Count ?? 0}</li>
                ";
            }

            var equipmentInfo = string.Empty;
            if (booking.Classroom?.Equipments != null && booking.Classroom.Equipments.Any())
            {
                var equipmentList = string.Join(", ", booking.Classroom.Equipments
                    .Where(e => e.IsWorking)
                    .Select(e => $"{e.EquipmentName} ({e.Quantity})"));
                equipmentInfo = $"<li><strong>Available Equipment:</strong> {equipmentList}</li>";
            }

            var body = $@"
                <h3>Booking Request {status}</h3>
                <p>Dear {booking.User.FullName},</p>
                <p>Your {bookingType} booking request has been {status.ToLower()}:</p>
                <ul>
                    <li><strong>Date:</strong> {booking.Date:MMMM dd, yyyy}</li>
                    <li><strong>Time:</strong> {booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}</li>
                    {(booking.Classroom != null ? $"<li><strong>Classroom:</strong> {booking.Classroom.Building} - Room {booking.Classroom.RoomNumber} (Capacity: {booking.Classroom.Capacity})</li>" : "")}
                    {equipmentInfo}
                    {(booking.Equipment != null ? $"<li><strong>Equipment:</strong> {booking.Equipment.Name} (Qty: {booking.Quantity})</li>" : "")}
                    {courseInfo}
                </ul>
                {(!isApproved && !string.IsNullOrEmpty(booking.RejectionReason) ? $"<p><strong>Reason:</strong> {booking.RejectionReason}</p>" : "")}
            ";

            await _emailService.SendEmail(booking.User.Email!, subject, body);
        }

        private async Task SendStudentNotifications(Booking booking, List<CourseStudent> students)
        {
            var courseNames = string.Empty;

            if (booking.BookingCourses != null && booking.BookingCourses.Any())
            {
                courseNames = string.Join(", ", booking.BookingCourses.Select(bc => bc.Course.CourseName));
            }
            else if (booking.Course != null)
            {
                courseNames = booking.Course.CourseName;
            }

            var equipmentInfo = string.Empty;
            if (booking.Classroom?.Equipments != null && booking.Classroom.Equipments.Any())
            {
                var equipmentList = string.Join(", ", booking.Classroom.Equipments
                    .Where(e => e.IsWorking)
                    .Select(e => $"{e.EquipmentName} ({e.Quantity})"));
                equipmentInfo = $"<p><strong>Available Equipment:</strong> {equipmentList}</p>";
            }

            foreach (var student in students.DistinctBy(s => s.StudentEmail))
            {
                try
                {
                    var subject = $"Classroom Reservation Confirmed - {courseNames}";
                    var body = $@"
                        <h3>Classroom Reservation Notification</h3>
                        <p>Dear {student.StudentName},</p>
                        <p>A classroom has been reserved for your course(s):</p>
                        <ul>
                            <li><strong>Course(s):</strong> {courseNames}</li>
                            <li><strong>Date:</strong> {booking.Date:MMMM dd, yyyy}</li>
                            <li><strong>Time:</strong> {booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}</li>
                            <li><strong>Location:</strong> {booking.Classroom?.Building} - Room {booking.Classroom?.RoomNumber}</li>
                            <li><strong>Capacity:</strong> {booking.Classroom?.Capacity} students</li>
                            <li><strong>Instructor:</strong> {booking.User.FullName}</li>
                        </ul>
                        {equipmentInfo}
                        {(string.IsNullOrEmpty(booking.Notes) ? "" : $"<p><strong>Additional Notes:</strong> {booking.Notes}</p>")}
                        <p>Please make sure to attend the class at the scheduled time and location.</p>
                    ";

                    await _emailService.SendEmail(student.StudentEmail, subject, body);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending email to {student.StudentEmail}: {ex.Message}");
                }
            }
        }
    }
}