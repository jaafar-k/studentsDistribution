namespace StudentsDistribution.Shared
{
    /// <summary>A student with the room (and seat) they were given for each of their subjects.</summary>
    public class StudentRoomsViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Language { get; set; } = "";
        public List<StudentSubjectRoomViewModel> Subjects { get; set; } = new();
    }

    public class StudentSubjectRoomViewModel
    {
        public int SubjectId { get; set; }
        public string SubjectEnglishName { get; set; } = "";
        public string SubjectFrenchName { get; set; } = "";
        // All null when the subject hasn't been distributed yet
        public int? DistributionId { get; set; }
        public int? Room { get; set; }
        public int? SeatRow { get; set; }
        public int? SeatColumn { get; set; }
    }
}
