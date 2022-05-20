using System.Text.Json.Serialization;

namespace StudentsDistribution.Server.Models
{
    public class Subject
    {
        public int Id { get; set; }
        public string Address { get; set; }
        public string FrenchName { get; set; }
        public string EnglishName { get; set; }
        public string Semester { get; set; }
        public List<Student> Students { get; set; } = new();
        public List<Room> Rooms { get; set; } = new();
        public Subject()
        {

        }
    }
}
