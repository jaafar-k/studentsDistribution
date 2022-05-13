using System.ComponentModel.DataAnnotations;
namespace StudentsDistribution.Shared
{
    public class StudentViewModel
    {

        [Required]
        [Display( Name = "Student Id")]
        public int Id { get; set; }
        
        [Required]
        [Display( Name = "Studnet Name")]
        public string Name { get; set; }

        [Required]
        [Display(Name = "Room Language")]
        public string Language { get; set; }
        [Display(Name = "Subjects")]
        public List<SubjectViewModel> Subjects { get; set; }
    }
}
