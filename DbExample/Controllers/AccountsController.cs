using DbExample.CustomAttribute;
using DbExample.Data;
using DbExample.Data.Entities;
using DbExample.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DbExample.Controllers
{
    public class AccountsController : Controller
    {
        private readonly AtpdbContext _context;
        public AccountsController(AtpdbContext context) => _context = context;

        // Helper: Compute CGPA and check if any course grade is < B
        private static (decimal cgpa, bool hasGradeBelowB) EvaluateScholarship(IEnumerable<RegistrationCourse> courses)
        {
            var graded = courses.Where(c => !string.IsNullOrWhiteSpace(c.Grade) && c.Grade != "IP").ToList();
            if (!graded.Any()) return (0m, false);

            decimal totalPoints = 0;
            decimal totalCredits = 0;
            bool belowB = false;

            foreach (var c in graded)
            {
                decimal cr = c.OfferedCourse?.Course?.CreditHours ?? c.CreditCompleted;
                if (cr <= 0) cr = 3;

                decimal gp = c.Grade.Trim().ToUpper() switch
                {
                    "A+" => 4.00m,
                    "A"  => 4.00m,
                    "A-" => 3.75m,
                    "B+" => 3.50m,
                    "B"  => 3.25m,
                    "B-" => 3.00m,
                    "C+" => 2.75m,
                    "C"  => 2.50m,
                    "D"  => 2.00m,
                    _    => 0.00m
                };

                if (gp < 3.25m) // Anything below B (3.25)
                {
                    belowB = true;
                }

                totalPoints += gp * cr;
                totalCredits += cr;
            }

            decimal cgpa = totalCredits > 0 ? Math.Round(totalPoints / totalCredits, 2) : 0m;
            return (cgpa, belowB);
        }

        // =========================================================
        // 1. ACCOUNTS PANEL – only Accounts & Admin roles
        // =========================================================
        [CustomAuthorize("Accounts", "Admin")]
        [HttpGet]
        public async Task<IActionResult> Panel()
        {
            var regs = await _context.Registrations
                .Include(r => r.Student).ThenInclude(s => s!.Program)
                .Include(r => r.Semester)
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.Course)
                .AsNoTracking()
                .OrderByDescending(r => r.RegistrationId)
                .ToListAsync();

            var scholarshipBills = await _context.SemesterBills
                .Where(b => b.PaymentOption.Contains("Scholarship"))
                .Select(b => b.RegistrationId)
                .Distinct()
                .ToListAsync();

            RegistrationSummary ToSummary(Registration r)
            {
                var (cgpa, belowB) = EvaluateScholarship(r.RegistrationCourses);
                return new RegistrationSummary
                {
                    RegistrationId     = r.RegistrationId,
                    StudentId          = r.studentId,
                    StudentName        = r.Student?.StudentName ?? "—",
                    StudentNo          = r.Student?.StudentNo  ?? "—",
                    SemesterId         = r.SemesterId,
                    SemesterName       = r.Semester?.semesterName ?? "—",
                    ProgramName        = r.Student?.Program?.ProgramName ?? "—",
                    CourseCount        = r.RegistrationCourses.Count,
                    TotalCredits       = r.RegistrationCourses.Sum(rc => rc.OfferedCourse?.Course?.CreditHours ?? rc.CreditCompleted),
                    Status             = r.Status,
                    CGPA               = cgpa,
                    HasGradeBelowB     = belowB,
                    ScholarshipApplied = scholarshipBills.Contains(r.RegistrationId)
                };
            }

            var vm = new AccountsApprovalViewModel
            {
                PendingRequests = regs.Where(r => r.Status == "Pending Approval").Select(ToSummary).ToList(),
                ApprovedItems   = regs.Where(r => r.Status == "Approved").Select(ToSummary).ToList(),
                EnrolledItems   = regs.Where(r => r.Status == "Enrolled").Select(ToSummary).ToList()
            };

            return View(vm);
        }

        // =========================================================
        // 2. STUDENT ACTION – Submit for Approval (Any authenticated user)
        // =========================================================
        [CustomAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestApproval(int registrationId, int studentId, int semesterId)
        {
            var reg = await _context.Registrations
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.Course)
                .FirstOrDefaultAsync(r => r.RegistrationId == registrationId);

            if (reg == null)
            {
                TempData["Error"] = "Registration record not found.";
                return RedirectToAction("RegisteredCourses", "Registration", new { studentId, semesterId });
            }

            decimal totalCredits = reg.RegistrationCourses
                .Sum(rc => rc.OfferedCourse?.Course?.CreditHours ?? rc.CreditCompleted);

            if (totalCredits < 9)
            {
                TempData["Error"] = $"Minimum 9 credits required to request approval. You have {totalCredits:0.#} credits enrolled.";
                return RedirectToAction("RegisteredCourses", "Registration", new { studentId, semesterId });
            }

            reg.Status = "Pending Approval";
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your registration has been submitted for Accounts approval. ✅";
            return RedirectToAction("RegisteredCourses", "Registration", new { studentId, semesterId });
        }

        // =========================================================
        // 3. ACCOUNTS ACTION – Approve a registration
        // =========================================================
        [CustomAuthorize("Accounts", "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int registrationId)
        {
            var reg = await _context.Registrations.FindAsync(registrationId);
            if (reg != null)
            {
                reg.Status = "Approved";
                await _context.SaveChangesAsync();
                TempData["Success"] = "Registration approved successfully. ✅";
            }
            return RedirectToAction(nameof(Panel));
        }

        // =========================================================
        // 4. ACCOUNTS ACTION – Reject / Send back to Enrolled
        // =========================================================
        [CustomAuthorize("Accounts", "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int registrationId)
        {
            var reg = await _context.Registrations.FindAsync(registrationId);
            if (reg != null)
            {
                reg.Status = "Enrolled";
                await _context.SaveChangesAsync();
                TempData["Error"] = "Registration has been rejected and returned to Enrolled status.";
            }
            return RedirectToAction(nameof(Panel));
        }

        // =========================================================
        // 5. ACCOUNTS ACTION – Apply Scholarship Discount (CGPA > 3.75 & No Grade < B)
        // =========================================================
        [CustomAuthorize("Accounts", "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyScholarship(int registrationId)
        {
            var reg = await _context.Registrations
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.Course)
                .FirstOrDefaultAsync(r => r.RegistrationId == registrationId);

            if (reg == null)
            {
                TempData["Error"] = "Registration not found.";
                return RedirectToAction(nameof(Panel));
            }

            var (cgpa, belowB) = EvaluateScholarship(reg.RegistrationCourses);
            if (cgpa <= 3.75m || belowB)
            {
                TempData["Error"] = $"Not eligible for scholarship. Requires CGPA > 3.75 and no course grade below B (Current CGPA: {cgpa:0.00}).";
                return RedirectToAction(nameof(Panel));
            }

            var bills = await _context.SemesterBills
                .Where(b => b.RegistrationId == registrationId)
                .ToListAsync();

            if (!bills.Any())
            {
                bills = new List<SemesterBill>
                {
                    new() { RegistrationId = registrationId, TotalAmount = 10000, PaymentOption = "Installment 1", Paymentdate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)) },
                    new() { RegistrationId = registrationId, TotalAmount = 10000, PaymentOption = "Installment 2", Paymentdate = DateOnly.FromDateTime(DateTime.Today.AddDays(37)) },
                    new() { RegistrationId = registrationId, TotalAmount =  5000, PaymentOption = "Installment 3", Paymentdate = DateOnly.FromDateTime(DateTime.Today.AddDays(67)) },
                };
                _context.SemesterBills.AddRange(bills);
            }

            if (bills.Any(b => b.PaymentOption.Contains("Scholarship")))
            {
                TempData["Error"] = "Scholarship discount has already been applied to this registration.";
                return RedirectToAction(nameof(Panel));
            }

            foreach (var b in bills)
            {
                b.TotalAmount = Math.Round(b.TotalAmount * 0.75m, 0); // 25% Scholarship Discount
                b.PaymentOption = $"{b.PaymentOption} (25% Scholarship)";
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"25% Merit Scholarship Discount applied! (CGPA: {cgpa:0.00}, All Grades ≥ B) 🎓";
            return RedirectToAction(nameof(Panel));
        }

        // =========================================================
        // 6. PAYMENT PAGE – Any authenticated user (after Approved)
        // =========================================================
        [CustomAuthorize]
        [HttpGet]
        public async Task<IActionResult> Payment(int studentId, int semesterId)
        {
            var student = await _context.Students
                .Include(s => s.Program)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            var semester = await _context.Semesters
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SemesterId == semesterId);

            if (student == null || semester == null) return NotFound();

            var registration = await _context.Registrations
                .Include(r => r.RegistrationCourses)
                    .ThenInclude(rc => rc.OfferedCourse)
                        .ThenInclude(oc => oc!.Course)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.studentId == studentId && r.SemesterId == semesterId);

            if (registration == null || registration.Status != "Approved")
            {
                TempData["Error"] = "Payment is only available after Accounts approval.";
                return RedirectToAction("RegisteredCourses", "Registration", new { studentId, semesterId });
            }

            var installments = await _context.SemesterBills
                .Where(b => b.RegistrationId == registration.RegistrationId)
                .ToListAsync();

            if (!installments.Any())
            {
                var defaults = new List<SemesterBill>
                {
                    new() { RegistrationId = registration.RegistrationId, TotalAmount = 10000, PaymentOption = "Installment 1", Paymentdate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)) },
                    new() { RegistrationId = registration.RegistrationId, TotalAmount = 10000, PaymentOption = "Installment 2", Paymentdate = DateOnly.FromDateTime(DateTime.Today.AddDays(37)) },
                    new() { RegistrationId = registration.RegistrationId, TotalAmount =  5000, PaymentOption = "Installment 3", Paymentdate = DateOnly.FromDateTime(DateTime.Today.AddDays(67)) },
                };
                _context.SemesterBills.AddRange(defaults);
                await _context.SaveChangesAsync();
                installments = defaults;
            }

            var billIds = installments.Select(b => b.BillId).ToList();
            var existingPayments = await _context.StudentPayments
                .Where(p => billIds.Contains(p.BillId))
                .ToListAsync();

            decimal totalCredits = registration.RegistrationCourses
                .Sum(rc => rc.OfferedCourse?.Course?.CreditHours ?? rc.CreditCompleted);

            var (cgpa, belowB) = EvaluateScholarship(registration.RegistrationCourses);

            var vm = new PaymentViewModel
            {
                Student               = student,
                Semester              = semester,
                Registration          = registration,
                Installments          = installments,
                ExistingPayments      = existingPayments,
                TotalAmount           = installments.Sum(b => b.TotalAmount),
                TotalCredits          = totalCredits,
                CourseCount           = registration.RegistrationCourses.Count,
                CGPA                  = cgpa,
                IsScholarshipEligible = cgpa > 3.75m && !belowB,
                ScholarshipApplied    = installments.Any(b => b.PaymentOption.Contains("Scholarship"))
            };

            return View(vm);
        }

        // =========================================================
        // 7. SUBMIT PAYMENT
        // =========================================================
        [CustomAuthorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakePayment(int billId, string bank, string transactionRef, int studentId, int semesterId)
        {
            bool alreadyPaid = await _context.StudentPayments
                .AnyAsync(p => p.BillId == billId && p.PaymentStatus == "Paid");

            if (alreadyPaid)
            {
                TempData["Error"] = "This installment has already been paid.";
                return RedirectToAction(nameof(Payment), new { studentId, semesterId });
            }

            var bill = await _context.SemesterBills.FindAsync(billId);
            if (bill == null)
            {
                TempData["Error"] = "Bill not found.";
                return RedirectToAction(nameof(Payment), new { studentId, semesterId });
            }

            var payment = new StudentPayment
            {
                BillId         = billId,
                Bank           = bank,
                InstallmentNo  = bill.BillId,
                PaymentStatus  = "Paid",
                TransactionRef = transactionRef
            };

            _context.StudentPayments.Add(payment);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Payment of BDT {bill.TotalAmount:N0} via {bank} recorded successfully! ";
            return RedirectToAction(nameof(Payment), new { studentId, semesterId });
        }
    }
}
