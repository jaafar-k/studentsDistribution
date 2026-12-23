namespace StudentsDistribution.Shared
{
    /// <summary>Adds rooms From..To (inclusive), all with the same capacity. From == To adds one room.</summary>
    public class RoomRangeRequest
    {
        public const int MaxNumber = 999;
        public const int MaxCapacity = 999;
        public const int MaxRooms = 100;

        public int From { get; set; }
        public int To { get; set; }
        public int Capacity { get; set; }
    }

    /// <summary>Numbers in the range that already existed are skipped, not updated.</summary>
    public class RoomRangeResult
    {
        public List<RoomViewModel> Added { get; set; } = new();
        public List<ushort> Skipped { get; set; } = new();
    }

    /// <summary>Subjects distributed into a room and how many students are seated there.</summary>
    public class RoomUsage
    {
        public List<int> SubjectIds { get; set; } = new();
        public int StudentCount { get; set; }
    }
}
