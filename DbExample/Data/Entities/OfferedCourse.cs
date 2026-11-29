using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DbExample.Data.Entities
{
    [Table("OfferedCourses")]
    public class OfferedCourse
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int OfferedCourseId { get; set; }

        [Required]
        [Range(1, 100)]
        public int Capacity { get; set; } = 40;

        [Required]
        [StringLength(50)]
        [Display(Name = "Section")]
        public string SectionName { get; set; } = "A";

        public int CourseId { get; set; }
        public int SemesterId { get; set; }
        public int FacultyMemberId { get; set; }
        
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }

        [ForeignKey(nameof(CourseId))]
        public virtual Course? Course { get; set; }

        [ForeignKey(nameof(SemesterId))]
        public virtual Semester? Semester { get; set; }

        [ForeignKey(nameof(FacultyMemberId))]
        public virtual FacultyMember? FacultyMember { get; set; }

        public virtual ICollection<RegistrationCourse> RegistrationCourses { get; set; } = new List<RegistrationCourse>();
    }
}
