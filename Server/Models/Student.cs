using StudentsDistribution.Client.Pages;
using StudentsDistribution.Shared;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace StudentsDistribution.Server.Models
{
    public class Student
    {
        public int Id { get; set; }
        public string Name { get; set; } = "UnKnown";
        public string Language { get; set; }
        [JsonIgnore]
        public List<Subject> Subjects { get; set; } = new();
        public List<Distribution> Distributions { get; set; }
        public Student()
        {
        }
        public Student(string name, string language)
        {
            Name = name;
            Language = language;
        }
    }
}

