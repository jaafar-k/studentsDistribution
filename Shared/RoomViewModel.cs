using System.ComponentModel.DataAnnotations;
namespace StudentsDistribution.Shared
{
    public class RoomViewModel
    {
        public int Id { get; set; }
        public ushort Number { get; set; }
        public ushort Capacity { get; set; }
        public int StudentCount => Students.Count;
        public bool IsFull => !(Students.Count < Capacity);
        public SubjectViewModel? Subject { get; set; }
        public List<StudentViewModel>? Students { get; set; } = new();
    }
}
