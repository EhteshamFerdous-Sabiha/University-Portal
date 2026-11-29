using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DbExample.Data.Entities
{
    [Table("Registrations")]
    public class Registration
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RegistrationId { get; set; }

        public int studentId { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Approved";

        public int ProgramId { get; set; }

        public int SemesterId { get; set; }

        [ForeignKey(nameof(studentId))]
        public virtual Student? Student { get; set; }

        [ForeignKey(nameof(SemesterId))]
        public virtual Semester? Semester { get; set; }

        [ForeignKey(nameof(ProgramId))]
        public virtual Programs? Program { get; set; }

        public virtual ICollection<RegistrationCourse> RegistrationCourses { get; set; } = new List<RegistrationCourse>();
    }
}
