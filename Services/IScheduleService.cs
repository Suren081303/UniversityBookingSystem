using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Services
{
    public interface IScheduleService
    {
        Task<List<ClassSchedule>> GetScheduleForClassroom(int classroomId);
        Task<List<ClassSchedule>> GetScheduleForDay(DayOfWeek dayOfWeek);
        Task<bool> IsClassroomOccupiedBySchedule(int classroomId, DateTime date, TimeSpan startTime, TimeSpan endTime);
    }
}