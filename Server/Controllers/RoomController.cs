using Microsoft.AspNetCore.Mvc;

using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Resources;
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
        public MyResponse<IEnumerable<RoomViewModel>> GetAllAsync()
        {
            var rooms = _rooms.GetAllAsync();
            return MyResponse.Success(rooms.Select(r => r.AsViewModel()), Messages.Get("LoadedRooms"));
        }

        [HttpGet("capacity")]
        public async Task<MyResponse<RoomCapacitySummary>> GetCapacityAsync(CancellationToken cancellationToken)
            => MyResponse.Success(await _rooms.GetCapacitySummaryAsync(cancellationToken), Messages.Get("LoadedRoomCapacity"));

        [HttpGet("{id}")]
        public async Task<MyResponse<RoomViewModel>> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            var room = await _rooms.GetById(id, cancellationToken);
            return MyResponse.Success(room.AsViewModel(), Messages.Get("LoadedRoom", room.Number));
        }

        [HttpPost]
        public async Task<MyResponse<RoomViewModel>> AddRoom([FromBody] Room Room, CancellationToken cancellationToken)
        {
            var room = await _rooms.AddRoomAsync(Room, cancellationToken);
            return MyResponse.Success(room.AsViewModel(), Messages.Get("AddedRoom", room.Number));
        }

        [HttpPost("range")]
        public async Task<MyResponse<RoomRangeResult>> AddRooms([FromBody] RoomRangeRequest request, CancellationToken cancellationToken)
        {
            var result = await _rooms.AddRoomsAsync(request, cancellationToken);
            var message = result.Skipped.Count > 0
                ? Messages.Get("AddedRoomsSkipped", result.Added.Count, string.Join(", ", result.Skipped))
                : result.Added.Count == 1
                    ? Messages.Get("AddedRoom", result.Added[0].Number)
                    : Messages.Get("AddedRooms", result.Added.Count);
            return MyResponse.Success(result, message);
        }

        [HttpGet("{id}/usage")]
        public async Task<MyResponse<RoomUsage>> GetUsageAsync(int id, CancellationToken cancellationToken)
            => MyResponse.Success(await _rooms.GetUsageAsync(id, cancellationToken), Messages.Get("LoadedRoomUsage"));

        [HttpPut]
        public async Task<MyResponse<RoomViewModel>> UpdateRoom([FromBody] Room room, CancellationToken cancellationToken)
        {
            await _rooms.UpdateRoomAsync(room, cancellationToken);
            return MyResponse.Success(room.AsViewModel(), Messages.Get("UpdatedRoom", room.Number));
        }

        [HttpDelete("{id}")]
        public async Task<MyResponse<ushort>> DeleteRoom(int id, CancellationToken cancellationToken)
        {
            var roomNumber = await _rooms.DeleteAsync(id, cancellationToken);
            return MyResponse.Success(roomNumber, Messages.Get("DeletedRoom", roomNumber));
        }
    }
}
