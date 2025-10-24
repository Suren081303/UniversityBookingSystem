using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityBookingSystem.Data;
using UniversityBookingSystem.Models;
using UniversityBookingSystem.Services;
using UniversityBookingSystem.ViewModels;

namespace UniversityBookingSystem.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IBookingService _bookingService;
        private readonly IEmailService _emailService;

        public BookingController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IBookingService bookingService,
            IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _bookingService = bookingService;
            _emailService = emailService;
        }

        // GET: /Booking/Index
        public async Task<IActionResult> Index(string status = "all")
        {
            var user = await _userManager.GetUserAsync(User);
            var isAdmin = User.IsInRole("Admin");

            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Classroom)
                    .ThenInclude(c => c.Equipments) // Updated to use Equipments collection
                .Include(b => b.Equipment)
                .Include(b => b.Course)
                .Include(b => b.BookingCourses)
                    .ThenInclude(bc => bc.Course)
                        .ThenInclude(c => c.CourseStudents)
                .AsQueryable();

            if (!isAdmin)
            {
                query = query.Where(b => b.UserId == user!.Id);
            }

            query = status.ToLower() switch
            {
                "pending" => query.Where(b => b.Status == BookingStatus.Pending),
                "confirmed" => query.Where(b => b.Status == BookingStatus.Confirmed),
                "rejected" => query.Where(b => b.Status == BookingStatus.Rejected),
                _ => query
            };

            var bookings = await query
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            ViewBag.StatusFilter = status;
            return View(bookings);
        }

        // GET: /Booking/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);

            ViewBag.Buildings = await _context.Classrooms
                .Where(c => c.IsActive)
                .Select(c => c.Building)
                .Distinct()
                .OrderBy(b => b)
                .ToListAsync();

            ViewBag.Equipment = await _context.Equipment
                .Where(e => e.IsActive)
                .OrderBy(e => e.Name)
                .ToListAsync();

            // Get all available equipment types from ClassroomEquipments
            ViewBag.EquipmentTypes = await _context.ClassroomEquipments
                .Select(e => e.EquipmentName)
                .Distinct()
                .OrderBy(e => e)
                .ToListAsync();

            var courses = await _context.Courses
                .Where(c => c.IsActive && (User.IsInRole("Admin") || c.InstructorId == user!.Id))
                .OrderBy(c => c.CourseName)
                .Select(c => new Course
                {
                    Id = c.Id,
                    CourseCode = c.CourseCode,
                    CourseName = c.CourseName,
                    StudentCount = c.CourseStudents.Count
                })
                .ToListAsync();

            ViewBag.Courses = courses;

            return View();
        }

        // POST: /Booking/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateBookingViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Invalid data submitted." });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found." });
            }

            if (model.EndTime <= model.StartTime)
            {
                return Json(new { success = false, message = "End time must be after start time." });
            }

            var teacherAvailable = await _bookingService.CheckTeacherAvailability(
                user.Id, model.Date, model.StartTime, model.EndTime);

            if (!teacherAvailable)
            {
                return Json(new
                {
                    success = false,
                    message = "You already have another booking at this time. Please choose a different time slot."
                });
            }

            var booking = new Booking
            {
                UserId = user.Id,
                Type = model.Type,
                Date = model.Date,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                Notes = model.Notes,
                Status = BookingStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                EmailSent = false
            };

            if (model.Type == BookingType.Classroom)
            {
                if (model.CourseIds == null || !model.CourseIds.Any())
                {
                    return Json(new
                    {
                        success = false,
                        message = "Please select at least one course for classroom booking."
                    });
                }

                if (!model.ClassroomId.HasValue)
                {
                    return Json(new { success = false, message = "Please select a classroom." });
                }

                var classroomAvailable = await _bookingService.CheckClassroomAvailability(
                    model.ClassroomId.Value, model.Date, model.StartTime, model.EndTime);

                if (!classroomAvailable)
                {
                    return Json(new
                    {
                        success = false,
                        message = "This classroom is not available at the selected time. It may be booked or have a scheduled class."
                    });
                }

                var courses = await _context.Courses
                    .Include(c => c.CourseStudents)
                    .Where(c => model.CourseIds.Contains(c.Id) && c.IsActive)
                    .ToListAsync();

                if (courses.Count != model.CourseIds.Count)
                {
                    return Json(new { success = false, message = "One or more selected courses not found." });
                }

                if (!User.IsInRole("Admin"))
                {
                    var unauthorizedCourse = courses.FirstOrDefault(c => c.InstructorId != user.Id);
                    if (unauthorizedCourse != null)
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"You can only book classrooms for your own courses. '{unauthorizedCourse.CourseName}' is not your course."
                        });
                    }
                }

                booking.ClassroomId = model.ClassroomId.Value;

                var totalStudents = courses.Sum(c => c.CourseStudents.Count);
                Console.WriteLine($"Classroom booking created for {courses.Count} course(s) with {totalStudents} total students");
            }
            else if (model.Type == BookingType.Equipment)
            {
                if (!model.EquipmentId.HasValue || !model.Quantity.HasValue || model.Quantity.Value <= 0)
                {
                    return Json(new { success = false, message = "Please select equipment and specify quantity." });
                }

                var equipmentAvailable = await _bookingService.CheckEquipmentAvailability(
                    model.EquipmentId.Value, model.Quantity.Value, model.Date, model.StartTime, model.EndTime);

                if (!equipmentAvailable)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Requested equipment quantity is not available at this time. Please reduce quantity or choose different time."
                    });
                }

                booking.EquipmentId = model.EquipmentId.Value;
                booking.Quantity = model.Quantity.Value;

                if (!string.IsNullOrWhiteSpace(model.EquipmentForClassroom))
                {
                    booking.EquipmentForClassroom = model.EquipmentForClassroom.Trim();
                }
            }

            try
            {
                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                if (model.Type == BookingType.Classroom && model.CourseIds != null && model.CourseIds.Any())
                {
                    foreach (var courseId in model.CourseIds)
                    {
                        var bookingCourse = new BookingCourse
                        {
                            BookingId = booking.Id,
                            CourseId = courseId,
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Set<BookingCourse>().Add(bookingCourse);
                    }
                    await _context.SaveChangesAsync();
                }

                return Json(new
                {
                    success = true,
                    message = "Booking created successfully! Your request is pending admin approval. You will be notified once approved."
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating booking: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = "An error occurred while creating the booking. Please try again."
                });
            }
        }

        // GET: /Booking/SearchClassrooms (AJAX)
        [HttpGet]
        public async Task<IActionResult> SearchClassrooms(
            DateTime date,
            string startTime,
            string endTime,
            int? minCapacity,
            string? equipmentName,
            int? equipmentQuantity,
            string? building)
        {
            if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end))
            {
                return Json(new { success = false, message = "Invalid time format. Please use HH:mm format." });
            }

            if (end <= start)
            {
                return Json(new { success = false, message = "End time must be after start time." });
            }

            try
            {
                var classrooms = await _bookingService.GetAvailableClassrooms(
                    date, start, end, minCapacity, equipmentName, equipmentQuantity, building);

                var result = classrooms.Select(c => new
                {
                    id = c.Id,
                    roomNumber = c.RoomNumber,
                    building = c.Building,
                    capacity = c.Capacity,
                    additionalNotes = c.AdditionalNotes,
                    // Equipment from ClassroomEquipments table
                    equipment = c.Equipments
                        .Where(e => e.IsWorking)
                        .Select(e => new
                        {
                            name = e.EquipmentName,
                            quantity = e.Quantity,
                            isWorking = e.IsWorking,
                            notes = e.Notes
                        })
                        .ToList()
                }).ToList();

                return Json(new { success = true, classrooms = result });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error searching classrooms: {ex.Message}");
                return Json(new { success = false, message = "Error searching for classrooms. Please try again." });
            }
        }

        // GET: /Booking/CheckEquipmentAvailability (AJAX)
        [HttpGet]
        public async Task<IActionResult> CheckEquipmentAvailability(
            int equipmentId,
            DateTime date,
            string startTime,
            string endTime)
        {
            if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end))
            {
                return Json(new { success = false, message = "Invalid time format." });
            }

            try
            {
                var availableQuantity = await _bookingService.GetAvailableEquipmentQuantity(
                    equipmentId, date, start, end);

                return Json(new { success = true, availableQuantity });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking equipment: {ex.Message}");
                return Json(new { success = false, availableQuantity = 0 });
            }
        }

        // GET: /Booking/Details (Admin only)
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Classroom)
                    .ThenInclude(c => c.Equipments) // Updated
                .Include(b => b.Equipment)
                .Include(b => b.Course)
                .Include(b => b.BookingCourses)
                    .ThenInclude(bc => bc.Course)
                        .ThenInclude(c => c.CourseStudents)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // POST: /Booking/Approve (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var result = await _bookingService.ApproveBooking(id, user!.Id);

                if (result)
                {
                    var booking = await _context.Bookings
                        .Include(b => b.BookingCourses)
                            .ThenInclude(bc => bc.Course)
                                .ThenInclude(c => c.CourseStudents)
                        .FirstOrDefaultAsync(b => b.Id == id);

                    var studentCount = booking?.BookingCourses?.Sum(bc => bc.Course.CourseStudents?.Count ?? 0) ?? 0;

                    if (studentCount > 0)
                    {
                        TempData["SuccessMessage"] = $"Booking approved successfully! Email notifications have been sent to {studentCount} student(s).";
                    }
                    else
                    {
                        TempData["SuccessMessage"] = "Booking approved successfully!";
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to approve booking. It may have already been processed.";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error approving booking: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while approving the booking.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Booking/Reject (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                TempData["ErrorMessage"] = "Please provide a reason for rejection.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var user = await _userManager.GetUserAsync(User);
                var result = await _bookingService.RejectBooking(id, user!.Id, reason);

                if (result)
                {
                    TempData["SuccessMessage"] = "Booking rejected successfully. Teacher has been notified.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Failed to reject booking. It may have already been processed.";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error rejecting booking: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while rejecting the booking.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Booking/Delete (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var booking = await _context.Bookings.FindAsync(id);
                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Booking not found.";
                    return RedirectToAction(nameof(Index));
                }

                _context.Bookings.Remove(booking);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Booking deleted successfully!";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting booking: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while deleting the booking.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Booking/Cancel (Teacher cancels own booking)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var booking = await _context.Bookings.FindAsync(id);

                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Booking not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (booking.UserId != user!.Id && !User.IsInRole("Admin"))
                {
                    TempData["ErrorMessage"] = "You can only cancel your own bookings.";
                    return RedirectToAction(nameof(Index));
                }

                if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed)
                {
                    TempData["ErrorMessage"] = "This booking cannot be cancelled.";
                    return RedirectToAction(nameof(Index));
                }

                booking.Status = BookingStatus.Cancelled;
                booking.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Booking cancelled successfully.";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error cancelling booking: {ex.Message}");
                TempData["ErrorMessage"] = "An error occurred while cancelling the booking.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}