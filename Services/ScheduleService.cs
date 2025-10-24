using Microsoft.EntityFrameworkCore;
using UniversityBookingSystem.Data;
using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Services
{
    public class ScheduleService : IScheduleService
    {
        private readonly ApplicationDbContext _context;

        public ScheduleService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ClassSchedule>> GetScheduleForClassroom(int classroomId)
        {
            return await _context.ClassSchedules
                .Include(cs => cs.Classroom)
                .Where(cs => cs.ClassroomId == classroomId && cs.IsActive)
                .OrderBy(cs => cs.DayOfWeek)
                .ThenBy(cs => cs.StartTime)
                .ToListAsync();
        }

        public async Task<List<ClassSchedule>> GetScheduleForDay(DayOfWeek dayOfWeek)
        {
            return await _context.ClassSchedules
                .Include(cs => cs.Classroom)
                .Where(cs => cs.DayOfWeek == dayOfWeek && cs.IsActive)
                .OrderBy(cs => cs.StartTime)
                .ToListAsync();
        }

        public async Task<bool> IsClassroomOccupiedBySchedule(int classroomId, DateTime date, TimeSpan startTime, TimeSpan endTime)
        {
            var dayOfWeek = date.DayOfWeek;

            return await _context.ClassSchedules
                .Where(cs => cs.ClassroomId == classroomId
                    && cs.DayOfWeek == dayOfWeek
                    && cs.IsActive
                    && date >= cs.SemesterStartDate
                    && date <= cs.SemesterEndDate
                    && ((cs.StartTime < endTime && cs.EndTime > startTime)))
                .AnyAsync();
        }
    }
}