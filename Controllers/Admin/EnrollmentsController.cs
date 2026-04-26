using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using SmartTutor.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class EnrollmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public EnrollmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Enrollments (A13)
        public async Task<IActionResult> Index(string searchString)
        {
            var query = _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(e => e.Student.FullName.Contains(searchString) || e.Student.Email.Contains(searchString));
            }

            var enrollments = await query.OrderByDescending(e => e.EnrolledAt).ToListAsync();
            return View(enrollments);
        }

        // POST: Enrollments/Suspend
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Suspend(int enrollmentId, string reason)
        {
            var enrollment = await _context.Enrollments.FindAsync(enrollmentId);
            if (enrollment != null)
            {
                enrollment.Status = EnrollmentStatus.Suspended;
                enrollment.SuspendedAt = DateTime.Now;
                enrollment.SuspendReason = reason;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: Enrollments/Resume
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resume(int enrollmentId)
        {
            var enrollment = await _context.Enrollments.FindAsync(enrollmentId);
            if (enrollment != null)
            {
                enrollment.Status = EnrollmentStatus.Active;
                enrollment.ResumedAt = DateTime.Now;
                enrollment.SuspendedAt = null;
                enrollment.SuspendReason = null;
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
