using DbExample.Data;
using DbExample.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace DbExample.Controllers
{
    public class CredentialController : Controller
    {
        private readonly AtpdbContext _context;

        public CredentialController(AtpdbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string uname = (model.Username ?? "").Trim().ToLower();
            string pwd = (model.Password ?? "").Trim();

            string role = "";
            string displayName = "";
            int? studentId = null;

            // Validate AIUB ID formats: X-XXXXX-X@student.aiub.edu, @faculty.aiub.edu, @accounts.aiub.edu
            bool isStudentFormat  = Regex.IsMatch(uname, @"^[a-z0-9]+-[a-z0-9]+-[a-z0-9]+@student\.aiub\.edu$");
            bool isAdminFormat    = Regex.IsMatch(uname, @"^[a-z0-9]+-[a-z0-9]+-[a-z0-9]+@faculty\.aiub\.edu$");
            bool isAccountsFormat = Regex.IsMatch(uname, @"^[a-z0-9]+-[a-z0-9]+-[a-z0-9]+@accounts\.aiub\.edu$");

            if (!isStudentFormat && !isAdminFormat && !isAccountsFormat)
            {
                ModelState.AddModelError(nameof(model.Username),
                    "ID must be in AIUB format: X-XXXXX-X@student.aiub.edu, X-XXXXX-X@faculty.aiub.edu, or X-XXXXX-X@accounts.aiub.edu");
                return View(model);
            }

            // 1. ADMIN LOGIN: X-XXXXX-X@faculty.aiub.edu
            if (isAdminFormat)
            {
                if (pwd == "admin" || pwd == "admin123" || pwd == "123456")
                {
                    role = "Admin";
                    displayName = "Faculty Admin (" + uname.Split('@')[0] + ")";
                }
                else
                {
                    ModelState.AddModelError(nameof(model.Password), "Incorrect password for Admin. Use 'admin' or '123456'.");
                    return View(model);
                }
            }
            // 2. ACCOUNTS LOGIN: X-XXXXX-X@accounts.aiub.edu
            else if (isAccountsFormat)
            {
                if (pwd == "accounts" || pwd == "accounts123" || pwd == "123456")
                {
                    role = "Accounts";
                    displayName = "Accounts Officer (" + uname.Split('@')[0] + ")";
                }
                else
                {
                    ModelState.AddModelError(nameof(model.Password), "Incorrect password for Accounts. Use 'accounts' or '123456'.");
                    return View(model);
                }
            }
            // 3. STUDENT LOGIN: X-XXXXX-X@student.aiub.edu
            else if (isStudentFormat)
            {
                if (pwd == "student" || pwd == "student123" || pwd == "123456" || pwd == "password")
                {
                    string idPart = uname.Split('@')[0];
                    var student = await _context.Students
                        .FirstOrDefaultAsync(s => s.StudentNo.ToLower() == idPart || s.Email.ToLower() == uname)
                        ?? await _context.Students.OrderBy(s => s.StudentId).FirstOrDefaultAsync();

                    role = "Student";
                    displayName = student?.StudentName ?? $"Student ({idPart})";
                    studentId = student?.StudentId ?? 1;
                }
                else
                {
                    ModelState.AddModelError(nameof(model.Password), "Incorrect password for Student. Use 'student' or '123456'.");
                    return View(model);
                }
            }

            if (string.IsNullOrEmpty(role))
            {
                ModelState.AddModelError(string.Empty, "Invalid AIUB ID or password. Please check your credentials.");
                return View(model);
            }

            // ==========================================
            // SET COOKIE CLAIMS (Cookie Authentication)
            // ==========================================
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, displayName),
                new Claim(ClaimTypes.Role, role),
                new Claim("Username", uname)
            };

            if (studentId.HasValue)
            {
                claims.Add(new Claim("StudentId", studentId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(claims, "DbAuth");
            var principal = new ClaimsPrincipal(identity);

            var authProps = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(60)
            };

            await HttpContext.SignInAsync("DbAuth", principal, authProps);

            // ==========================================
            // SET SESSION VALUES
            // ==========================================
            HttpContext.Session.SetString("username", uname);
            HttpContext.Session.SetString("role", role);
            HttpContext.Session.SetString("displayName", displayName);

            if (studentId.HasValue)
            {
                HttpContext.Session.SetInt32("studentId", studentId.Value);
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            if (role == "Accounts")
            {
                return RedirectToAction("Panel", "Accounts");
            }
            else if (role == "Student" && studentId.HasValue)
            {
                return RedirectToAction("Register", "Registration", new { studentId = studentId.Value });
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [HttpPost]
        public async Task<IActionResult> LogOut()
        {
            await HttpContext.SignOutAsync("DbAuth");
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Credential");
        }

        public IActionResult Denied()
        {
            return View();
        }
    }
}
