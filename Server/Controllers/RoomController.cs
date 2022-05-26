using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RoomController : ControllerBase
    {
        private readonly RoomService _rooms;
        public RoomController(RoomService rooms) 
            => _rooms = rooms;

        [HttpGet]
        public async Task<IEnumerable<RoomViewModel>> GetAllAsync()
        {
            var rooms = await _rooms.GetAllAsync();
            return rooms.Select(r => r.AsViewModel());
        }

        [HttpGet("{id}")]
        public async Task<RoomViewModel> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            var room = await _rooms.GetById(id, cancellationToken);
            return room.AsViewModel();
        }

        [HttpPost]
        public async Task<RoomViewModel> AddRoom([FromBody] Room Room, CancellationToken cancellationToken)
        {
            var room = await _rooms.AddRoomAsync(Room, cancellationToken);
            return room.AsViewModel();
        }

        [HttpPut]
        public async Task<RoomViewModel> UpdateRoom([FromBody] Room room, CancellationToken cancellationToken)
        {
            await _rooms.UpdateRoomAsync(room, cancellationToken);
            return room.AsViewModel();
        }

        [HttpDelete("{id}")]
        public async Task DeleteRoom(int id, CancellationToken cancellationToken)
            => await _rooms.DeleteAsync(id, cancellationToken);
    }
}
