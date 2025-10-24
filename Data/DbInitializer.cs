using Microsoft.AspNetCore.Identity;
using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            // Ensure database is created
            await context.Database.EnsureCreatedAsync();

            // Create roles
            string[] roleNames = { "Admin", "Teacher" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }

            // Create Admin user
            if (await userManager.FindByEmailAsync("admin@metaclass.am") == null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = "admin@metaclass.am",
                    Email = "admin@metaclass.am",
                    FirstName = "System",
                    LastName = "Administrator",
                    EmailConfirmed = true,
                    MustChangePassword = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }

            // Create sample teachers
            var teachers = new[]
            {
                new { Email = "teacher1@metaclass.am", FirstName = "John", LastName = "Smith" },
                new { Email = "teacher2@metaclass.am", FirstName = "Sarah", LastName = "Johnson" },
                new { Email = "teacher3@metaclass.am", FirstName = "Michael", LastName = "Brown" }
            };

            foreach (var teacher in teachers)
            {
                if (await userManager.FindByEmailAsync(teacher.Email) == null)
                {
                    var teacherUser = new ApplicationUser
                    {
                        UserName = teacher.Email,
                        Email = teacher.Email,
                        FirstName = teacher.FirstName,
                        LastName = teacher.LastName,
                        EmailConfirmed = true,
                        MustChangePassword = true
                    };

                    var result = await userManager.CreateAsync(teacherUser, "Teacher@123");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(teacherUser, "Teacher");
                    }
                }
            }

            // Seed Classrooms
            if (!context.Classrooms.Any())
            {
                var classrooms = new[]
                {
                    new Classroom { Building = "Science Building", RoomNumber = "101", Capacity = 30, IsActive = true, AdditionalNotes = "Projector and whiteboard available" },
                    new Classroom { Building = "Science Building", RoomNumber = "102", Capacity = 25, IsActive = true, AdditionalNotes = "Computer lab with 25 PCs" },
                    new Classroom { Building = "Main Building", RoomNumber = "201", Capacity = 50, IsActive = true, AdditionalNotes = "Large lecture hall with microphone" },
                    new Classroom { Building = "Main Building", RoomNumber = "202", Capacity = 40, IsActive = true, AdditionalNotes = "Smart board installed" },
                    new Classroom { Building = "Arts Building", RoomNumber = "301", Capacity = 35, IsActive = true, AdditionalNotes = "Art studio with natural light" },
                    new Classroom { Building = "Arts Building", RoomNumber = "302", Capacity = 20, IsActive = true, AdditionalNotes = "Small seminar room" },
                    new Classroom { Building = "Technology Building", RoomNumber = "401", Capacity = 30, IsActive = true, AdditionalNotes = "Computer lab with specialized software" },
                    new Classroom { Building = "Library Building", RoomNumber = "501", Capacity = 15, IsActive = true, AdditionalNotes = "Quiet study room" }
                };

                context.Classrooms.AddRange(classrooms);
                await context.SaveChangesAsync();

                // Seed Classroom Equipment
                var classroomEquipments = new[]
                {
                    new ClassroomEquipment { ClassroomId = 1, EquipmentName = "Projector", Quantity = 1, IsWorking = true, Notes = "HD Projector" },
                    new ClassroomEquipment { ClassroomId = 1, EquipmentName = "Whiteboard", Quantity = 2, IsWorking = true, Notes = "Wall mounted" },
                    new ClassroomEquipment { ClassroomId = 2, EquipmentName = "Computer", Quantity = 25, IsWorking = true, Notes = "Student computers" },
                    new ClassroomEquipment { ClassroomId = 2, EquipmentName = "Projector", Quantity = 1, IsWorking = true, Notes = "Teacher computer" },
                    new ClassroomEquipment { ClassroomId = 3, EquipmentName = "Projector", Quantity = 1, IsWorking = true, Notes = "Large screen" },
                    new ClassroomEquipment { ClassroomId = 3, EquipmentName = "Microphone", Quantity = 2, IsWorking = true, Notes = "Wireless microphones" },
                    new ClassroomEquipment { ClassroomId = 4, EquipmentName = "Smart Board", Quantity = 1, IsWorking = true, Notes = "Interactive whiteboard" },
                    new ClassroomEquipment { ClassroomId = 5, EquipmentName = "Easel", Quantity = 20, IsWorking = true, Notes = "Art easels" },
                    new ClassroomEquipment { ClassroomId = 6, EquipmentName = "Whiteboard", Quantity = 1, IsWorking = true, Notes = "Small whiteboard" },
                    new ClassroomEquipment { ClassroomId = 7, EquipmentName = "Computer", Quantity = 30, IsWorking = true, Notes = "High-performance computers" },
                    new ClassroomEquipment { ClassroomId = 7, EquipmentName = "Projector", Quantity = 1, IsWorking = true, Notes = "4K Projector" },
                    new ClassroomEquipment { ClassroomId = 8, EquipmentName = "Whiteboard", Quantity = 1, IsWorking = true, Notes = "Small board" }
                };

                context.ClassroomEquipments.AddRange(classroomEquipments);
                await context.SaveChangesAsync();
            }

            // Seed Equipment (for equipment bookings)
            if (!context.Equipment.Any())
            {
                var equipment = new[]
                {
                    new Equipment { Name = "Projector", TotalQuantity = 10, AvailableQuantity = 10, Category = "Audio-Visual", Description = "Portable HD projectors" },
                    new Equipment { Name = "Laptop", TotalQuantity = 15, AvailableQuantity = 15, Category = "Computing", Description = "Dell Latitude laptops" },
                    new Equipment { Name = "Microphone", TotalQuantity = 8, AvailableQuantity = 8, Category = "Audio-Visual", Description = "Wireless microphones" },
                    new Equipment { Name = "Whiteboard Markers", TotalQuantity = 50, AvailableQuantity = 50, Category = "Stationery", Description = "Assorted colors" },
                    new Equipment { Name = "Extension Cable", TotalQuantity = 20, AvailableQuantity = 20, Category = "Electronics", Description = "10-foot extension cables" },
                    new Equipment { Name = "Portable Speaker", TotalQuantity = 6, AvailableQuantity = 6, Category = "Audio-Visual", Description = "Bluetooth speakers" },
                    new Equipment { Name = "Document Camera", TotalQuantity = 4, AvailableQuantity = 4, Category = "Audio-Visual", Description = "HD document cameras" },
                    new Equipment { Name = "Tablet", TotalQuantity = 12, AvailableQuantity = 12, Category = "Computing", Description = "iPad tablets for presentations" }
                };

                context.Equipment.AddRange(equipment);
                await context.SaveChangesAsync();
            }

            // Seed Class Schedules
            if (!context.ClassSchedules.Any())
            {
                var semesterStart = new DateTime(2025, 9, 1);
                var semesterEnd = new DateTime(2025, 12, 20);

                var schedules = new[]
                {
                    new ClassSchedule { ClassroomId = 1, CourseName = "Introduction to Programming", CourseCode = "CS101", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0), InstructorName = "Dr. Anderson", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 1, CourseName = "Data Structures", CourseCode = "CS201", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(15, 0, 0), InstructorName = "Dr. Williams", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 2, CourseName = "Calculus I", CourseCode = "MATH101", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0), InstructorName = "Prof. Thompson", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 2, CourseName = "Linear Algebra", CourseCode = "MATH201", DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(16, 0, 0), InstructorName = "Prof. Davis", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 3, CourseName = "Database Systems", CourseCode = "CS301", DayOfWeek = DayOfWeek.Monday, StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(17, 0, 0), InstructorName = "Dr. Martinez", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 4, CourseName = "English Literature", CourseCode = "ENG101", DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0), InstructorName = "Dr. Robinson", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 4, CourseName = "World History", CourseCode = "HIST201", DayOfWeek = DayOfWeek.Friday, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(12, 0, 0), InstructorName = "Prof. Garcia", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd },
                    new ClassSchedule { ClassroomId = 7, CourseName = "Computer Networks Lab", CourseCode = "CS302L", DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(12, 0, 0), InstructorName = "Dr. Lee", SemesterStartDate = semesterStart, SemesterEndDate = semesterEnd }
                };

                context.ClassSchedules.AddRange(schedules);
                await context.SaveChangesAsync();
            }

            // Seed Courses
            if (!context.Courses.Any())
            {
                var teacher1 = await userManager.FindByEmailAsync("teacher1@metaclass.am");
                var teacher2 = await userManager.FindByEmailAsync("teacher2@metaclass.am");
                var teacher3 = await userManager.FindByEmailAsync("teacher3@metaclass.am");

                if (teacher1 != null && teacher2 != null && teacher3 != null)
                {
                    var courses = new[]
                    {
                        new Course { CourseCode = "CS101", CourseName = "Introduction to Programming", Description = "Learn programming fundamentals with C#", InstructorId = teacher1.Id },
                        new Course { CourseCode = "CS201", CourseName = "Data Structures & Algorithms", Description = "Advanced data structures and algorithms", InstructorId = teacher1.Id },
                        new Course { CourseCode = "MATH101", CourseName = "Calculus I", Description = "Differential and integral calculus", InstructorId = teacher2.Id },
                        new Course { CourseCode = "MATH201", CourseName = "Linear Algebra", Description = "Matrices, vectors, and linear transformations", InstructorId = teacher2.Id },
                        new Course { CourseCode = "ENG101", CourseName = "English Literature", Description = "Introduction to English literature", InstructorId = teacher3.Id },
                        new Course { CourseCode = "PHYS101", CourseName = "Physics I", Description = "Mechanics and thermodynamics", InstructorId = teacher3.Id }
                    };

                    context.Courses.AddRange(courses);
                    await context.SaveChangesAsync();

                    // Seed Course Students
                    var cs101 = courses[0];
                    var math101 = courses[2];
                    var eng101 = courses[4];

                    var students = new[]
                    {
                        new CourseStudent { CourseId = cs101.Id, StudentEmail = "student1@metaclass.am", StudentName = "Alice Johnson" },
                        new CourseStudent { CourseId = cs101.Id, StudentEmail = "student2@metaclass.am", StudentName = "Bob Smith" },
                        new CourseStudent { CourseId = cs101.Id, StudentEmail = "student3@metaclass.am", StudentName = "Charlie Brown" },
                        new CourseStudent { CourseId = math101.Id, StudentEmail = "student1@metaclass.am", StudentName = "Alice Johnson" },
                        new CourseStudent { CourseId = math101.Id, StudentEmail = "student4@metaclass.am", StudentName = "Diana Prince" },
                        new CourseStudent { CourseId = eng101.Id, StudentEmail = "student2@metaclass.am", StudentName = "Bob Smith" },
                        new CourseStudent { CourseId = eng101.Id, StudentEmail = "student5@metaclass.am", StudentName = "Eve Davis" }
                    };

                    context.CourseStudents.AddRange(students);
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}