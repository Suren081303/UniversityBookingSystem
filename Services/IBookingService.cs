using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Services
{
    public interface IBookingService
    {
        Task<bool> CheckClassroomAvailability(int classroomId, DateTime date, TimeSpan startTime, TimeSpan endTime, int? excludeBookingId = null);
        Task<bool> CheckEquipmentAvailability(int equipmentId, int quantity, DateTime date, TimeSpan startTime, TimeSpan endTime);
        Task<bool> CheckTeacherAvailability(string userId, DateTime date, TimeSpan startTime, TimeSpan endTime, int? excludeBookingId = null);
        Task<List<Classroom>> GetAvailableClassrooms(DateTime date, TimeSpan startTime, TimeSpan endTime, int? minCapacity, string? equipmentName, int? equipmentQuantity, string? building);
        Task<int> GetAvailableEquipmentQuantity(int equipmentId, DateTime date, TimeSpan startTime, TimeSpan endTime);
        Task<bool> ApproveBooking(int bookingId, string approvedByUserId);
        Task<bool> RejectBooking(int bookingId, string rejectedByUserId, string reason);
    }
}