using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Server.Services
{
    public class RoomService
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Room> _rooms;

        public RoomService(AppDbContext context)
        {
            _context = context;
            _rooms = _context.Rooms;
        }

        public IEnumerable<Room> GetAllAsync()
            => _rooms.AsEnumerable();

        public async Task<Room> GetById(int id, CancellationToken cancellationToken) 
            => await _rooms.SingleOrDefaultAsync(r => r.Id== id, cancellationToken);

        public async Task<Room> AddRoomAsync(Room room, CancellationToken cancellationToken)
        {
            await _rooms.AddAsync(room, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return room;
        }

        public async Task<Room> UpdateRoomAsync(Room room, CancellationToken cancellationToken)
        {
            _rooms.Update(room);
            await _context.SaveChangesAsync(cancellationToken);
            return room;
        }

        public async Task<ushort> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            Room room = await GetById(id,cancellationToken);
            _rooms.Remove(room);
            await _context.SaveChangesAsync(cancellationToken);
            return room.Number;
        }
    }
}
