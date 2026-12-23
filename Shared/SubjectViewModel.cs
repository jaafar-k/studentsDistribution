namespace StudentsDistribution.Shared
{
    public class SubjectViewModel
    {
        public int Id { get; set; }
        public string Address { get; set; }
        public string EnglishName { get; set; }
        public string FrenchName { get; set; }
        public string Semester { get; set; }
        public DateTime? ExamStart { get; set; }
        public IList<StudentViewModel> Students { get; set; }
        public IList<DistributionViewModel> Distributions { get; set; }
    }
}
