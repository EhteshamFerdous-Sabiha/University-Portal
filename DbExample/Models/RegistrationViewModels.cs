using DbExample.Data.Entities;
using System.ComponentModel.DataAnnotations;

namespace DbExample.Models
{
    public class OfferedCourseItemViewModel
    {
        public int OfferedCourseId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public decimal CreditHours { get; set; }
        public string SectionName { get; set; } = string.Empty;
        public string FacultyName { get; set; } = string.Empty;
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public int Capacity { get; set; }
        public int RegisteredCount { get; set; }
        public int AvailableSeats => Capacity - RegisteredCount;
        public bool IsRegisteredByCurrentStudent { get; set; }
    }

    public class StudentRegistrationViewModel
    {
        public int SelectedStudentId { get; set; }
        public int SelectedSemesterId { get; set; }
        public Student? Student { get; set; }
        public Semester? Semester { get; set; }
        public List<Student> AllStudents { get; set; } = new();
        public List<Semester> AllSemesters { get; set; } = new();
        public List<OfferedCourseItemViewModel> OfferedCourses { get; set; } = new();
        public List<RegistrationCourse> CurrentRegisteredCourses { get; set; } = new();
        public decimal TotalCreditsEnrolled => CurrentRegisteredCourses.Sum(rc => rc.OfferedCourse?.Course?.CreditHours ?? rc.CreditCompleted);
    }

    public class RegisteredCoursesDetailsViewModel
    {
        public Student? Student { get; set; }
        public Semester? Semester { get; set; }
        public Registration? Registration { get; set; }
        public List<RegistrationCourse> RegisteredCourses { get; set; } = new();
        public decimal TotalCredits => RegisteredCourses.Sum(rc => rc.OfferedCourse?.Course?.CreditHours ?? rc.CreditCompleted);
    }
}
