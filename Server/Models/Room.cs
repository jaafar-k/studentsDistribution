using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Models
{
    public class Room
    {
        public int Id { get; set; }
        public ushort Number { get; set; }
        public ushort Capacity { get; set; }

        public List<Distribution>? Distributions { get; set; }

        public Room() { }

        public RoomViewModel AsViewModel()
            => new RoomViewModel
            {
                Id = Id,
                Number = Number,
                Capacity = Capacity
            };
    }
}
