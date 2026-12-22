namespace StudentsDistribution.Shared
{
    public class RoomCapacitySummary
    {
        public int RoomCount { get; set; }
        public int TotalSeats { get; set; }
        public string? LargestSubjectName { get; set; }
        public int LargestSubjectStudents { get; set; }
    }
}
