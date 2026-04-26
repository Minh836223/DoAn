using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTutor.Data;
using System.Linq;
using System.Threading.Tasks;

namespace SmartTutor.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Dashboard/Index (A10 & A11)
        public async Task<IActionResult> Index()
        {
            var totalRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed)
                .SumAsync(o => o.TotalPrice);

            var pendingOrders = await _context.Orders
                .Include(o => o.Student)
                .Include(o => o.Course)
                .Where(o => o.PaymentStatus != Models.PaymentStatus.Completed)
                .ToListAsync();

            // 1. Monthly Revenue
            var currentYear = System.DateTime.Now.Year;
             var monthlyRevenue = await _context.Orders
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed && o.OrderDate.Year == currentYear)
                .GroupBy(o => o.OrderDate.Month)
                .Select(g => new { Month = g.Key, Revenue = g.Sum(o => o.TotalPrice) })
                .ToDictionaryAsync(x => x.Month, x => x.Revenue);

            var revenueData = new System.Collections.Generic.Dictionary<int, decimal>();
            for (int i = 1; i <= 12; i++)
            {
                revenueData[i] = monthlyRevenue.ContainsKey(i) ? monthlyRevenue[i] : 0;
            }

            // 2. Course Sales
            var courseSales = await _context.Orders
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed)
                .GroupBy(o => o.CourseID)
                .Select(g => new { CourseID = g.Key, SalesCount = g.Count() })
                .ToListAsync();

            var courseIds = courseSales.Select(cs => cs.CourseID).ToList();
            var courses = await _context.Courses.Where(c => courseIds.Contains(c.CourseID)).ToListAsync();

            var courseSalesFull = courseSales.Select(cs => new 
            {
                CourseName = courses.FirstOrDefault(c => c.CourseID == cs.CourseID)?.CourseName ?? "Khóa học bị xóa",
                SalesCount = cs.SalesCount
            }).ToList();

            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.MonthlyRevenue = revenueData;
            ViewBag.TopSellingCourses = courseSalesFull.OrderByDescending(c => c.SalesCount).Take(5).ToList();
            ViewBag.WorstSellingCourses = courseSalesFull.OrderBy(c => c.SalesCount).Take(5).ToList();

            // 3. Detailed Instructor Revenue (By Month & Instructor)
            var instructorRevenueDetails = await _context.Orders
                .Include(o => o.Course)
                    .ThenInclude(c => c.CourseAssignments)
                        .ThenInclude(ca => ca.Instructor)
                            .ThenInclude(i => i.User)
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed && o.OrderDate.Year == currentYear)
                .ToListAsync();

            var instructorMonthlyData = instructorRevenueDetails
                .SelectMany(o => o.Course.CourseAssignments
                    .Where(ca => ca.Status == Models.AssignmentStatus.Accepted)
                    .Select(ca => new 
                    {
                        Month = o.OrderDate.Month,
                        InstructorName = ca.Instructor.User.FullName,
                        CommissionRate = ca.CommissionRate,
                        Amount = o.TotalPrice * (ca.CommissionRate / 100m)
                    }))
                .GroupBy(x => new { x.Month, x.InstructorName, x.CommissionRate })
                .Select(g => new 
                {
                    Month = g.Key.Month,
                    InstructorName = g.Key.InstructorName,
                    CommissionRate = g.Key.CommissionRate,
                    Total = g.Sum(x => x.Amount)
                })
                .OrderByDescending(x => x.Month)
                .ThenBy(x => x.InstructorName)
                .ToList();

            ViewBag.InstructorMonthlyData = instructorMonthlyData;

            // --- BỔ SUNG CÁC THỐNG KÊ CÒN THIẾU CHO DASHBOARD ---
            ViewBag.TotalUsers = await _context.Users.CountAsync();
            ViewBag.TotalCourses = await _context.Courses.CountAsync(c => c.IsActive);
            ViewBag.TotalEnrollments = await _context.Enrollments.CountAsync(e => e.Status == Models.EnrollmentStatus.Active);
            
            ViewBag.RecentEnrollments = await _context.Enrollments
                .Include(e => e.Student)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrolledAt)
                .Take(5)
                .ToListAsync();

            ViewBag.Instructors = await _context.Users
                .Where(u => u.Role == Models.UserRole.Instructor)
                .OrderByDescending(u => u.UserID)
                .Take(5)
                .ToListAsync();

            return View();
        }
 
        // GET: Dashboard/InstructorPayments (A12)
        public async Task<IActionResult> InstructorPayments()
        {
            // Simple mockup for Instructor Payments calculation based on completed orders
            // Formula: SUM(Order.TotalPrice * CourseAssignments.CommissionRate / 100)
            
            var completedOrders = await _context.Orders
                .Include(o => o.Course)
                .ThenInclude(c => c.CourseAssignments)
                .ThenInclude(ca => ca.Instructor)
                .ThenInclude(i => i.User)
                .Where(o => o.PaymentStatus == Models.PaymentStatus.Completed)
                .ToListAsync();

            // Calculate per instructor - only for ACCEPTED assignments
            var instructorEarnings = completedOrders
                .SelectMany(o => o.Course.CourseAssignments
                    .Where(ca => ca.Status == Models.AssignmentStatus.Accepted)
                    .Select(ca => new 
                    { 
                        InstructorName = ca.Instructor.User.FullName,
                        Earning = o.TotalPrice * (ca.CommissionRate / 100m)
                    }))
                .GroupBy(x => x.InstructorName)
                .Select(g => new 
                {
                    InstructorName = g.Key,
                    TotalEarnings = g.Sum(x => x.Earning)
                })
                .ToList();

            ViewBag.InstructorEarnings = instructorEarnings;

            return View();
        }

        // GET: Dashboard/ManageReviews
        public async Task<IActionResult> ManageReviews()
        {
            var reviews = await _context.CourseReviews
                .Include(r => r.Student)
                .Include(r => r.Course)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            return View(reviews);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleReviewVisibility(int id)
        {
            var review = await _context.CourseReviews.FindAsync(id);
            if (review == null) return NotFound();

            review.IsVisible = !review.IsVisible;
            _context.Update(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đánh giá #{id} đã được {(review.IsVisible ? "HIỆN" : "ẨN")}!";
            return RedirectToAction(nameof(ManageReviews));
        }

        // POST: Dashboard/DeleteReview/5
        [HttpPost]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var review = await _context.CourseReviews.FindAsync(id);
            if (review == null) return NotFound();

            _context.CourseReviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đánh giá #{id} đã được XÓA vĩnh viễn khỏi hệ thống.";
            return RedirectToAction(nameof(ManageReviews));
        }
    }
}
