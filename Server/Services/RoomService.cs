using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using System.Collections.ObjectModel;

namespace StudentsDistribution.Server.Services
{
    public class RoomService
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Room> _rooms;
        private readonly DbSet<Student> _students;
        private readonly DbSet<Subject> _subjects;

        public RoomService(AppDbContext context)
        {
            _context = context;
            _rooms = _context.Rooms;
            _students = context.Students;
            _subjects = context.Subjects;
        }
        public async Task<IEnumerable<Room>> GetAllAsync()
        {
            var rooms = _rooms.Include(r => r.Subject);
            await rooms.ForEachAsync(r =>
            {
                r.Students = new Collection<Student>(_students.Where(s => s.Room == r).ToList());
            });
            return rooms.AsEnumerable();
        }

        public async Task<Room> GetByNumber(ushort number, CancellationToken cancellationToken) => await _rooms.SingleOrDefaultAsync(r => r.Number == number, cancellationToken);
        public async Task<Room> GetById(int id, CancellationToken cancellationToken) => await _rooms.Include(r=>r.Students).Include(r=>r.Subject).SingleOrDefaultAsync(r => r.Id== id, cancellationToken);
        public async Task<Room> GetByCapacity(ushort capacity, CancellationToken cancellationToken) => await _rooms.SingleOrDefaultAsync(r => r.Capacity == capacity, cancellationToken);
        public async Task<Room> GetEmptyRoom(CancellationToken cancellationToken) => await _rooms.SingleOrDefaultAsync(r => r.IsFull, cancellationToken);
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
        public async Task DeleteAsync(int id, CancellationToken cancellationToken)
        {
            Room room = await GetById(id,cancellationToken);
            _rooms.Remove(room);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
