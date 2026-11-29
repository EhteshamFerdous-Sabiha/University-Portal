using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DbExample.Data.Entities
{
    [Table("RegistrationCourses")]
    public class RegistrationCourse
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RegistrationCourseId { get; set; }

        public int RegistrationId { get; set; }

        public int OfferingId { get; set; }

        [Column(TypeName = "decimal(18, 2)")]
        public decimal CreditCompleted { get; set; }

        [StringLength(10)]
        public string Grade { get; set; } = "IP";

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Enrolled";

        [ForeignKey(nameof(RegistrationId))]
        public virtual Registration? Registration { get; set; }

        [ForeignKey(nameof(OfferingId))]
        public virtual OfferedCourse? OfferedCourse { get; set; }
    }
}
