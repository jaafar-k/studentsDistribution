using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RoomController : ControllerBase
    {
        private readonly RoomService _rooms;
        public RoomController(RoomService rooms) => _rooms = rooms;

        [HttpGet]
        public async Task<IEnumerable<Room>> GetAllAsync() => await _rooms.GetAllAsync();

        [HttpGet("{id}")]
        public async Task<Room> GetEmptyRoom(int id, CancellationToken cancellationToken)
        {
            return await _rooms.GetById(id, cancellationToken);
        }

        [HttpPost]
        public async Task<Room> AddRoom([FromBody] Room Room, CancellationToken cancellationToken)
        {
            return await _rooms.AddRoomAsync(Room, cancellationToken);
        }

        [HttpDelete("{id}")]
        public async Task<bool> DeleteRoom(int id, CancellationToken cancellationToken)
        {
            await _rooms.DeleteAsync(id, cancellationToken); return true;
        }

        [HttpPut("{id}")]
        public async Task<bool> UpdateRoom([FromBody] Room room, CancellationToken cancellationToken)
        {
            await _rooms.UpdateRoomAsync(room, cancellationToken); return true;
        }
    }
}
