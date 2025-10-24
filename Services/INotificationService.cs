using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Services
{
    public interface INotificationService
    {
        Task CreateNotification(string userId, string title, string message, NotificationType type, int? bookingId = null);
        Task<List<Notification>> GetUserNotifications(string userId, bool unreadOnly = false);
        Task<int> GetUnreadCount(string userId);
        Task MarkAsRead(int notificationId);
        Task MarkAllAsRead(string userId);
    }
}