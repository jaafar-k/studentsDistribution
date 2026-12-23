namespace StudentsDistribution.Shared
{
    public class DashboardViewModel
    {
        public int SubjectCount { get; set; }
        public int StudentCount { get; set; }
        public int EnglishStudentCount { get; set; }
        public int FrenchStudentCount { get; set; }
        public int RoomCount { get; set; }
        public int SeatCount { get; set; }
        public List<DashboardSubjectViewModel> Subjects { get; set; } = new();
    }

    public class DashboardSubjectViewModel
    {
        public int Id { get; set; }
        public string EnglishName { get; set; } = "";
        public string FrenchName { get; set; } = "";
        public string Semester { get; set; } = "";
        public int StudentCount { get; set; }
        // Has students but no distributions, and fits in the available seats
        public bool NeedsDistribution { get; set; }
        public bool ExceedsSeats { get; set; }
        public List<DashboardDistributionViewModel> Distributions { get; set; } = new();
    }

    public class DashboardDistributionViewModel
    {
        public int Id { get; set; }
        public ushort RoomNumber { get; set; }
        public int EnglishCount { get; set; }
        public int FrenchCount { get; set; }
    }
}
