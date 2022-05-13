using System.Text.Json.Serialization;

namespace StudentsDistribution.Server.Models
{
    public class Subject
    {
        public int id { get; set; }
        public string Address { get; set; }
        public string Name { get; set; } = "Unkown";
        public string Semester { get; set; }
        public string Language { get; set; }

        [JsonIgnore]
        public List<Student> Students { get; set; } = new();
        public Subject()
        {

        }
        public Subject(string address, string name, string language, string semester)
        {
            Address = address;
            Name = name;
            Semester = semester;
            Language = language;
        }
    }
}
