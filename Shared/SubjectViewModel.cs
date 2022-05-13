using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StudentsDistribution.Shared
{
    public class SubjectViewModel
    {
        [Required]
        [Display(Name = "Subject Name")]
        public string Name { get; set; }
        [Required]
        public string Semester { get; set; }
        [Required]
        public string Language { get; set; }
    }
}
