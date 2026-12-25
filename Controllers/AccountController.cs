using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using APQPDashboard.Data;
using APQPDashboard.Models;
using APQPDashboard.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using System.Text.RegularExpressions;
using System.IO;
using APQPDashboard.Services;

namespace APQPDashboard.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<AccountController> _logger;
        private readonly IFtpService _ftpService;
        public AccountController(AppDbContext context, IWebHostEnvironment webHostEnvironment, ILogger<AccountController> logger, IFtpService ftpService)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            _logger = logger;
            _ftpService = ftpService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            try
            {
                var user = _context.Users
                    .Include(u => u.Role)
                    .Include(u => u.Department)
                    .FirstOrDefault(u => u.BadgeNumber == model.BadgeNumber);

                if (user == null)
                {
                    ModelState.AddModelError("", "Badge Number tidak ditemukan.");
                    return View(model);
                }
                if (user.Role == null)
                {
                    ModelState.AddModelError("", "Data role untuk user ini tidak valid. Hubungi Administrator.");
                    return View(model);
                }
                if (string.IsNullOrEmpty(user.PasswordHash))
                {
                    ModelState.AddModelError("", "Akun ini tidak memiliki password. Hubungi Administrator.");
                    _logger.LogWarning("Login failed for user {BadgeNumber}: PasswordHash is null or empty.", model.BadgeNumber);
                    return View(model);
                }

                bool isPasswordValid = BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash);

                if (!isPasswordValid)
                {
                    ModelState.AddModelError("", "Password salah.");
                    return View(model);
                }
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Fullname),
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Role, user.Role.RoleName),
                    new Claim("BadgeNumber", user.BadgeNumber),
                    new Claim("Department", user.Department?.DepartmentName ?? string.Empty)
                };
                var claimsIdentity = new ClaimsIdentity(claims, "MyCookieAuth");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true
                };
                await HttpContext.SignInAsync(
                    "MyCookieAuth",
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FATAL ERROR on AccountController.Login for user {BadgeNumber}", model.BadgeNumber);
                ModelState.AddModelError("", "Terjadi error internal. Silakan coba lagi atau hubungi administrator.");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            ViewBag.Roles = _context.Roles.ToList();
            ViewBag.Departments = _context.Departments.ToList();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            try
            {
                ViewBag.Roles = await _context.Roles.ToListAsync();
                ViewBag.Departments = await _context.Departments.ToListAsync();
                if (!ModelState.IsValid)
                {
                    return View(model);
                }
                if (await _context.Users.AnyAsync(u => u.BadgeNumber == model.BadgeNumber || u.Email == model.Email))
                {
                    ModelState.AddModelError("", "Badge Number atau Email sudah terdaftar.");
                    return View(model);
                }
                string? signaturePathToSave = null;
                var selectedRole = await _context.Roles.FindAsync(model.RoleId);
                if (selectedRole != null && selectedRole.RoleName == "Manager")
                {
                    if (model.SignatureFile == null || model.SignatureFile.Length == 0)
                    {
                        ModelState.AddModelError("SignatureFile", "Manager wajib mengupload file tanda tangan.");
                        return View(model);
                    }
                    string fileExtension = Path.GetExtension(model.SignatureFile.FileName);
                    if (string.IsNullOrEmpty(fileExtension) || fileExtension.ToLower() != ".png")
                    {
                        ModelState.AddModelError("SignatureFile", "File tanda tangan harus dalam format .png");
                        return View(model);
                    }
                    var selectedDept = await _context.Departments.FindAsync(model.DepartmentId);
                    if (selectedDept == null)
                    {
                        ModelState.AddModelError("DepartmentId", "Department tidak valid.");
                        return View(model);
                    }
                    string safeName = Regex.Replace(model.Fullname, @"\s+", "");
                    string fileName = $"{selectedRole.RoleName}_{selectedDept.DepartmentName}_{safeName}.png";
                    string ftpDirectory = "Signatures";
                    try
                    {
                        await _ftpService.UploadFileToPathAsync(model.SignatureFile, ftpDirectory, fileName);
                        signaturePathToSave = $"/images/{fileName}";
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Gagal mengupload file signature ke FTP untuk user {BadgeNumber}", model.BadgeNumber);
                        ModelState.AddModelError("", $"Gagal menyimpan file signature: {ex.Message}");
                        return View(model);
                    }
                }
                var passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
                var newUser = new User
                {
                    Fullname = model.Fullname,
                    BadgeNumber = model.BadgeNumber,
                    Email = model.Email,
                    RoleId = model.RoleId,
                    DepartmentId = model.DepartmentId,
                    PasswordHash = passwordHash,
                    SignaturePath = signaturePathToSave
                };
                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FATAL ERROR on AccountController.Register for user {BadgeNumber}", model.BadgeNumber);
                ViewBag.Roles = await _context.Roles.ToListAsync();
                ViewBag.Departments = await _context.Departments.ToListAsync();
                ModelState.AddModelError("", "Terjadi error internal. Silakan coba lagi atau hubungi administrator.");
                return View(model);
            }
        }
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("MyCookieAuth");
            return RedirectToAction("Index", "Home");
        }
    }
}
