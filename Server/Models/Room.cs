namespace StudentsDistribution.Server.Models
{
    public class Room
    {
        public int Id { get; set; }
        public ushort Number { get; set; }
        public ushort Capacity { get; set; }
        public bool IsFull { get { try { return !(Students.Count < Capacity); } catch(Exception e) { return false; } } }
        public ICollection<Student>? Students { get; set; } = null;
        public Room()
        {

        }
        public Room(ushort number, ushort capacity)
        {
            Number = number;
            Capacity = capacity;
        }
    }
}
