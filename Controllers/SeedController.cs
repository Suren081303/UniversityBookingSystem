using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniversityBookingSystem.Data;
using UniversityBookingSystem.Models;

namespace UniversityBookingSystem.Controllers
{
    public class SeedController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public SeedController(ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                await DbInitializer.Initialize(_context, _userManager, _roleManager);
                return Content("✅ Database seeded successfully! You can now login with admin@metaclass.am / Admin@123");
            }
            catch (Exception ex)
            {
                return Content($"❌ Error seeding database: {ex.Message}\n\nInner: {ex.InnerException?.Message}");
            }
        }
    }
}