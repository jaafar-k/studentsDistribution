using System.ComponentModel.DataAnnotations;
namespace StudentsDistribution.Shared
{
    public class RoomViewModel
    {

        [Required]
        [Display( Name = "Room Id")]
        public int Id { get; set; }
        
        [Required]
        [Display( Name = "Room Number")]
        public ushort Number { get; set; }

        [Required]
        [Display(Name = "Room Capacity")]
        public ushort Capacity { get; set; }

        [Required]
        [Display(Name = "Room Full")]
        public bool IsFull{ get; set; }
    }
}
