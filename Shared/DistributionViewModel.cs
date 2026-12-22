namespace StudentsDistribution.Shared
{
    public class DistributionViewModel
    {
        public int Id { get; set; }
        public SubjectViewModel Subject { get; set; }
        public RoomViewModel Room { get; set; }
        public List<StudentViewModel> Students { get; set; } = new();
        public List<int?>? Seats { get; set; }
    }
}

