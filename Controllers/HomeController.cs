using APQPDashboard.Data;
using APQPDashboard.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Text;
namespace APQPDashboard.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<HomeController> _logger;
        public HomeController(AppDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }
        public IActionResult Index()
        {
            try
            {
                IQueryable<APQPProject> projectsQuery = _context.APQPProjects
                                                                .Include(p => p.Customer);
                bool isManager = User.IsInRole("Manager");
                bool isStaff = User.IsInRole("Staff");
                if (!isManager && !isStaff)
                {
                    projectsQuery = projectsQuery.Where(p => p.IsVisibleOnHome == true);
                }
                var projects = projectsQuery
                                .OrderByDescending(p => p.ProjectId)
                                .ToList();
                return View(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FATAL ERROR on HomeController.Index");
                var errorMessages = new StringBuilder();
                Exception? currentEx = ex;
                while (currentEx != null)
                {
                    errorMessages.AppendLine(currentEx.Message);
                    errorMessages.AppendLine(currentEx.StackTrace);
                    errorMessages.AppendLine("---");
                    currentEx = currentEx.InnerException;
                }
                return Content($"<h1>Error: Gagal memuat data</h1><pre>{errorMessages.ToString()}</pre>", "text/html");
            }
        }
    }
}
