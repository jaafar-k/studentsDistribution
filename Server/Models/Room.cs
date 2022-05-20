using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace StudentsDistribution.Server.Models
{
    public class Room
    {
        [Key]
        public int Id { get; set; }
        public ushort Number { get; set; }
        public ushort Capacity { get; set; }
        public int StudentCount => Students.Count;
        public bool IsFull => !(Students.Count < Capacity);
        public Subject? Subject { get; set; }
        public ICollection<Student>? Students { get; set; } = new List<Student>();
        
        public Room() { }
        public Room(ushort number, ushort capacity)
        {
            Number = number;
            Capacity = capacity;
        }
    }
}
