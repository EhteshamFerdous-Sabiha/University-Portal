using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DbExample.Data.Entities
{
    [Table("Semesters")]
    public class Semester
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SemesterId { get; set; }

        public int AcademicYearId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Semester Name")]
        public string semesterName { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateOnly StartDate { get; set; }

        [DataType(DataType.Date)]
        public DateOnly EndDate { get; set; }

        public virtual ICollection<OfferedCourse> OfferedCourses { get; set; } = new List<OfferedCourse>();
        public virtual ICollection<Registration> Registrations { get; set; } = new List<Registration>();
    }
}
