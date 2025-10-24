using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityBookingSystem.Data;
using UniversityBookingSystem.Models;
using UniversityBookingSystem.Services;

namespace UniversityBookingSystem.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly INotificationService _notificationService;

        public DashboardController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, INotificationService notificationService)
        {
            _context = context;
            _userManager = userManager;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            ViewBag.UserFullName = user?.FullName ?? User.Identity!.Name;
            if (user == null)
            {
                return NotFound();
            }

            var isAdmin = User.IsInRole("Admin");

            if (isAdmin)
            {
                ViewBag.TotalBookings = await _context.Bookings.CountAsync();
                ViewBag.PendingBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Pending);
                ViewBag.ConfirmedBookings = await _context.Bookings.CountAsync(b => b.Status == BookingStatus.Confirmed);
                ViewBag.TotalClassrooms = await _context.Classrooms.CountAsync(c => c.IsActive);
                ViewBag.TotalEquipment = await _context.Equipment.CountAsync(e => e.IsActive);
                ViewBag.TotalUsers = await _userManager.Users.CountAsync();
            }
            else
            {
                ViewBag.MyBookings = await _context.Bookings.CountAsync(b => b.UserId == user.Id);
                ViewBag.PendingBookings = await _context.Bookings.CountAsync(b => b.UserId == user.Id && b.Status == BookingStatus.Pending);
                ViewBag.ConfirmedBookings = await _context.Bookings.CountAsync(b => b.UserId == user.Id && b.Status == BookingStatus.Confirmed);
            }

            var recentBookings = isAdmin
                ? await _context.Bookings
                    .Include(b => b.User)
                    .Include(b => b.Classroom)
                    .Include(b => b.Equipment)
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(5)
                    .ToListAsync()
                : await _context.Bookings
                    .Include(b => b.Classroom)
                    .Include(b => b.Equipment)
                    .Where(b => b.UserId == user.Id)
                    .OrderByDescending(b => b.CreatedAt)
                    .Take(5)
                    .ToListAsync();

            ViewBag.RecentBookings = recentBookings;
            ViewBag.UnreadNotifications = await _notificationService.GetUnreadCount(user.Id);

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetNotifications()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false });
            }

            var notifications = await _notificationService.GetUserNotifications(user.Id, unreadOnly: true);

            return Json(new
            {
                success = true,
                notifications = notifications.Select(n => new
                {
                    id = n.Id,
                    title = n.Title,
                    message = n.Message,
                    type = n.Type.ToString(),
                    createdAt = n.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                    isRead = n.IsRead
                })
            });
        }

        [HttpPost]
        public async Task<IActionResult> MarkNotificationAsRead(int id)
        {
            await _notificationService.MarkAsRead(id);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllNotificationsAsRead()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Json(new { success = false });
            }

            await _notificationService.MarkAllAsRead(user.Id);
            return Json(new { success = true });
        }
    }
}