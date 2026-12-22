namespace StudentsDistribution.Server.Models
{
    public class Distribution
    {
        public int Id { get; set; }
        public Subject Subject { get; set; }
        public Room Room { get; set; }
        public List<Student> Students { get; set; } = new();
        // Seat layout: student id per seat position, null = empty seat; null layout = default arrangement
        public List<int?>? Seats { get; set; }

        public Distribution() { }
        public Distribution(Subject subject, Room room, List<Student> students)
        {
            Subject = subject;
            Room = room;
            Students = students;
        }

    }
}
