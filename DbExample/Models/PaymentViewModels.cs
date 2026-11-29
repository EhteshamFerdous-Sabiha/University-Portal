using DbExample.Data.Entities;

namespace DbExample.Models
{
    // ── Accounts Panel ──────────────────────────────────────────────────────────
    public class AccountsApprovalViewModel
    {
        public List<RegistrationSummary> PendingRequests    { get; set; } = new();
        public List<RegistrationSummary> ApprovedItems      { get; set; } = new();
        public List<RegistrationSummary> EnrolledItems      { get; set; } = new();
    }

    public class RegistrationSummary
    {
        public int     RegistrationId        { get; set; }
        public string  StudentName           { get; set; } = string.Empty;
        public string  StudentNo             { get; set; } = string.Empty;
        public int     StudentId             { get; set; }
        public int     SemesterId            { get; set; }
        public string  SemesterName          { get; set; } = string.Empty;
        public string  ProgramName           { get; set; } = string.Empty;
        public int     CourseCount           { get; set; }
        public decimal TotalCredits          { get; set; }
        public string  Status                { get; set; } = string.Empty;

        // Scholarship & CGPA info
        public decimal CGPA                  { get; set; }
        public bool    HasGradeBelowB        { get; set; }
        public bool    IsScholarshipEligible => CGPA > 3.75m && !HasGradeBelowB;
        public bool    ScholarshipApplied    { get; set; }
    }

    // ── Payment Page ────────────────────────────────────────────────────────────
    public class PaymentViewModel
    {
        public Student?             Student               { get; set; }
        public Semester?            Semester              { get; set; }
        public Registration?        Registration          { get; set; }
        public List<SemesterBill>   Installments          { get; set; } = new();
        public List<StudentPayment> ExistingPayments      { get; set; } = new();
        public decimal              TotalAmount           { get; set; }
        public decimal              TotalCredits          { get; set; }
        public int                  CourseCount           { get; set; }
        public decimal              CGPA                  { get; set; }
        public bool                 IsScholarshipEligible { get; set; }
        public bool                 ScholarshipApplied    { get; set; }
    }
}
