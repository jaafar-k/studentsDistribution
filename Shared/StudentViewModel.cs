namespace StudentsDistribution.Shared
{
    public class StudentViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Language { get; set; }
        public RoomViewModel Room { get; set; }
        public List<SubjectViewModel> Subjects { get; set; }
        public List<DistributionViewModel> Distributions { get; set; }
    }
}
