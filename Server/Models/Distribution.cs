using Microsoft.CodeAnalysis.CSharp.Syntax;
using StudentsDistribution.Client.Pages;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Models
{
    public class Distribution
    {
        public int Id { get; set; }
        public Subject Subject { get; set; }
        public Room Room { get; set; }
        public List<Student> Students { get; set; } = new();

        public Distribution() { }
        public Distribution(Subject subject, Room room, List<Student> students)
        {
            Subject = subject;
            Room = room;
            Students = students;
        }

    }
}
