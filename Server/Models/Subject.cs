using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Models
{
    public class Subject
    {
        public int Id { get; set; }
        public string Address { get; set; }
        public string FrenchName { get; set; }
        public string EnglishName { get; set; }
        public string Semester { get; set; }
        // Local wall-clock time of the exam, null = not scheduled
        public DateTime? ExamStart { get; set; }
        public List<Student> Students { get; set; } = new();
        public List<Distribution> Distributions { get; set; } = new();

        public Subject() { }
    }
}