using DbExample.CustomAttribute;
using DbExample.Data;
using DbExample.Data.Entities;
using DbExample.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DbExample.Controllers
{
    [CustomAuthorize]
    public class RegistrationController : Controller
    {
        private readonly AtpdbContext _context;

        public RegistrationController(AtpdbContext context)
        {
            _context = context;
        }

        
        [HttpGet]
        public async Task<IActionResult> Semesters()
        {
            var list = await _context.Semesters
                .AsNoTracking()
                .OrderByDescending(s => s.SemesterId)
                .ToListAsync();

            return View(list);
        }

        [HttpGet]
        public IActionResult CreateSemester()
        {
            return View(new Semester
            {
                AcademicYearId = DateTime.Today.Year,
                StartDate = DateOnly.FromDateTime(DateTime.Today),
                EndDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(4))
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSemester(Semester semester)
        {
            if (ModelState.IsValid)
            {
                _context.Semesters.Add(semester);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Semester '{semester.semesterName}' added successfully!";
                return RedirectToAction(nameof(Semesters));
            }
            return View(semester);
        }

        
        [HttpGet]
        public async Task<IActionResult> OfferedCourses(int? semesterId)
        {
            var semesters = await _context.Semesters.AsNoTracking().ToListAsync();
            ViewBag.Semesters = semesters;

            var activeSemesterId = semesterId ?? semesters.OrderByDescending(s => s.SemesterId).FirstOrDefault()?.SemesterId ?? 0;
            ViewBag.ActiveSemesterId = activeSemesterId;

            var list = await _context.OfferedCourses
                .Include(oc => oc.Course)
                .Include(oc => oc.Semester)
                .Include(oc => oc.FacultyMember)
                .Include(oc => oc.RegistrationCourses)
                .Where(oc => activeSemesterId == 0 || oc.SemesterId == activeSemesterId)
                .OrderBy(oc => oc.Course != null ? oc.Course.Code : "")
                .ThenBy(oc => oc.SectionName)
                .AsNoTracking()
                .ToListAsync();

            return View(list);
        }

        [HttpGet]
        public async Task<IActionResult> CreateOfferedCourse()
        {
            await PopulateOfferedCourseDropdowns();
            return View(new OfferedCourse
            {
                Capacity = 40,
                SectionName = "A",
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(9, 30)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOfferedCourse(OfferedCourse model)
        {
            // Duplicate check: Same Course + Same Semester + Same Section
            bool exists = await _context.OfferedCourses
                .AnyAsync(oc => oc.CourseId == model.CourseId &&
                                oc.SemesterId == model.SemesterId &&
                                oc.SectionName == model.SectionName.Trim());

            if (exists)
            {
                ModelState.AddModelError(nameof(model.SectionName), $"Section '{model.SectionName}' is already offered for this course in this semester.");
            }

            if (ModelState.IsValid)
            {
                model.SectionName = model.SectionName.Trim().ToUpper();
                _context.OfferedCourses.Add(model);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Course offering & section created successfully!";
                return RedirectToAction(nameof(OfferedCourses), new { semesterId = model.SemesterId });
            }

            await PopulateOfferedCourseDropdowns(model.CourseId, model.SemesterId, model.FacultyMemberId);
            return View(model);
        }

        private async Task PopulateOfferedCourseDropdowns(int? courseId = null, int? semesterId = null, int? facultyId = null)
        {
            var courses = await _context.Courses.AsNoTracking().OrderBy(c => c.Code).ToListAsync();
            var semesters = await _context.Semesters.AsNoTracking().OrderByDescending(s => s.SemesterId).ToListAsync();
            var faculties = await _context.FacultyMember.AsNoTracking().OrderBy(f => f.FullName).ToListAsync();

            ViewBag.Courses = new SelectList(courses.Select(c => new { c.CourseId, Name = $"{c.Code} - {c.Title} ({c.CreditHours} Cr)" }), "CourseId", "Name", courseId);
            ViewBag.Semesters = new SelectList(semesters, "SemesterId", "semesterName", semesterId);
            ViewBag.Faculties = new SelectList(faculties, "FacultyMemberId", "FullName", facultyId);
        }

        
        [HttpGet]
        public async Task<IActionResult> Register(int? studentId, int? semesterId)
        {
            var allStudents = await _context.Students.AsNoTracking().OrderBy(s => s.StudentName).ToListAsync();
            var allSemesters = await _context.Semesters.AsNoTracking().OrderByDescending(s => s.SemesterId).ToListAsync();

            var sessionStudentId = HttpContext.Session.GetInt32("studentId");
            var currentStudentId = studentId ?? sessionStudentId ?? allStudents.FirstOrDefault()?.StudentId ?? 0;
            var currentSemesterId = semesterId ?? allSemesters.FirstOrDefault()?.SemesterId ?? 0;

            var currentStudent = await _context.Students
                .Include(s => s.Program)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.StudentId == currentStudentId);

            var currentSemester = await _context.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SemesterId == currentSemesterId);

            
            var existingReg = await _context.Registrations
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.Course)
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.FacultyMember)
                .FirstOrDefaultAsync(r => r.studentId == currentStudentId && r.SemesterId == currentSemesterId);

            var enrolledOfferingIds = existingReg?.RegistrationCourses.Select(rc => rc.OfferingId).ToHashSet() ?? new HashSet<int>();

            
            var offerings = await _context.OfferedCourses
                .Include(oc => oc.Course)
                .Include(oc => oc.FacultyMember)
                .Include(oc => oc.RegistrationCourses)
                .Where(oc => oc.SemesterId == currentSemesterId)
                .OrderBy(oc => oc.Course != null ? oc.Course.Code : "")
                .ThenBy(oc => oc.SectionName)
                .AsNoTracking()
                .ToListAsync();

            var offeredCourseItems = offerings.Select(oc => new OfferedCourseItemViewModel
            {
                OfferedCourseId = oc.OfferedCourseId,
                CourseCode = oc.Course?.Code ?? "N/A",
                CourseTitle = oc.Course?.Title ?? "N/A",
                CreditHours = oc.Course?.CreditHours ?? 0,
                SectionName = oc.SectionName,
                FacultyName = oc.FacultyMember?.FullName ?? "TBA",
                StartTime = oc.StartTime,
                EndTime = oc.EndTime,
                Capacity = oc.Capacity,
                RegisteredCount = oc.RegistrationCourses.Count,
                IsRegisteredByCurrentStudent = enrolledOfferingIds.Contains(oc.OfferedCourseId)
            }).ToList();

            var viewModel = new StudentRegistrationViewModel
            {
                SelectedStudentId = currentStudentId,
                SelectedSemesterId = currentSemesterId,
                Student = currentStudent,
                Semester = currentSemester,
                AllStudents = allStudents,
                AllSemesters = allSemesters,
                OfferedCourses = offeredCourseItems,
                CurrentRegisteredCourses = existingReg?.RegistrationCourses.ToList() ?? new List<RegistrationCourse>()
            };

            return View(viewModel);
        }

        // POST: Add Section / Course
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnrollSection(int studentId, int semesterId, int offeringId)
        {
            var offering = await _context.OfferedCourses
                .Include(oc => oc.Course)
                .Include(oc => oc.RegistrationCourses)
                .FirstOrDefaultAsync(oc => oc.OfferedCourseId == offeringId);

            if (offering == null)
            {
                TempData["Error"] = "Offered course section not found.";
                return RedirectToAction(nameof(Register), new { studentId, semesterId });
            }

            // Check capacity
            if (offering.RegistrationCourses.Count >= offering.Capacity)
            {
                TempData["Error"] = $"Section '{offering.SectionName}' is completely full (Capacity: {offering.Capacity}).";
                return RedirectToAction(nameof(Register), new { studentId, semesterId });
            }

            var student = await _context.Students.FindAsync(studentId);
            if (student == null) return NotFound();

            // Find or create registration record for student + semester
            var registration = await _context.Registrations
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                .FirstOrDefaultAsync(r => r.studentId == studentId && r.SemesterId == semesterId);

            if (registration == null)
            {
                registration = new Registration
                {
                    studentId = studentId,
                    SemesterId = semesterId,
                    ProgramId = student.ProgramId,
                    Status = "Enrolled"
                };
                _context.Registrations.Add(registration);
                await _context.SaveChangesAsync();
            }

            // Check if student is already enrolled in this exact course (different section)
            bool alreadyInCourse = registration.RegistrationCourses
                .Any(rc => rc.OfferedCourse?.CourseId == offering.CourseId);

            if (alreadyInCourse)
            {
                TempData["Error"] = $"You are already enrolled in course '{offering.Course?.Code}'. You cannot enroll in two sections of the same course.";
                return RedirectToAction(nameof(Register), new { studentId, semesterId });
            }

            // Enroll
            var regCourse = new RegistrationCourse
            {
                RegistrationId = registration.RegistrationId,
                OfferingId = offering.OfferedCourseId,
                CreditCompleted = offering.Course?.CreditHours ?? 0,
                Grade = "IP", // In Progress
                Status = "Enrolled"
            };

            _context.RegistrationCourses.Add(regCourse);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Successfully added {offering.Course?.Code} (Section {offering.SectionName})!";
            return RedirectToAction(nameof(Register), new { studentId, semesterId });
        }

        // POST: Drop / Remove Section
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DropSection(int studentId, int semesterId, int registrationCourseId)
        {
            var item = await _context.RegistrationCourses
                .Include(rc => rc.OfferedCourse)
                    .ThenInclude(oc => oc!.Course)
                .FirstOrDefaultAsync(rc => rc.RegistrationCourseId == registrationCourseId);

            if (item != null)
            {
                string code = item.OfferedCourse?.Course?.Code ?? "Course";
                _context.RegistrationCourses.Remove(item);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Dropped {code} successfully.";
            }

            return RedirectToAction(nameof(Register), new { studentId, semesterId });
        }

        // ==========================================
        // 4. VIEW DETAILS: REGISTERED COURSES PAGE
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> RegisteredCourses(int studentId, int semesterId)
        {
            var student = await _context.Students
                .Include(s => s.Program)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            var semester = await _context.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SemesterId == semesterId);

            if (student == null || semester == null)
            {
                return NotFound();
            }

            var registration = await _context.Registrations
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.Course)
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.FacultyMember)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.studentId == studentId && r.SemesterId == semesterId);

            var viewModel = new RegisteredCoursesDetailsViewModel
            {
                Student = student,
                Semester = semester,
                Registration = registration,
                RegisteredCourses = registration?.RegistrationCourses.ToList() ?? new List<RegistrationCourse>()
            };

            return View(viewModel);
        }
    }
}
