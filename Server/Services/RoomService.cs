using Microsoft.EntityFrameworkCore;

using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;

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
            => await _rooms.SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
                ?? throw new DistributionException("Room not found");

        // Distribution needs total seats >= the student count of the subject being distributed
        public async Task<RoomCapacitySummary> GetCapacitySummaryAsync(CancellationToken cancellationToken)
        {
            var rooms = await _rooms.GroupBy(r => 1)
                .Select(g => new { Count = g.Count(), Seats = g.Sum(r => (int)r.Capacity) })
                .SingleOrDefaultAsync(cancellationToken);

            var largest = await _context.Subjects
                .Select(s => new { s.EnglishName, Students = s.Students.Count })
                .OrderByDescending(s => s.Students).ThenBy(s => s.EnglishName)
                .FirstOrDefaultAsync(cancellationToken);

            return new RoomCapacitySummary
            {
                RoomCount = rooms?.Count ?? 0,
                TotalSeats = rooms?.Seats ?? 0,
                LargestSubjectName = largest?.EnglishName,
                LargestSubjectStudents = largest?.Students ?? 0
            };
        }

        public async Task<Room> AddRoomAsync(Room room, CancellationToken cancellationToken)
        {
            if (_rooms.Any(r => r.Number == room.Number))
                throw new DistributionException("Room " + room.Number + " already exists");
            if (room.Number < 0 || room.Number > 999)
                throw new DistributionException(room.Number + " is not a valid room number");
            if (room.Capacity < 1 || room.Capacity > 999)
                throw new DistributionException(room.Capacity + " is not a valid room capacity");
            else
            {
                await _rooms.AddAsync(room, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
                return room;
            }
        }

        public async Task<Room> UpdateRoomAsync(Room room, CancellationToken cancellationToken)
        {
            if (_rooms.Where(r => r.Id != room.Id).Any(r => r.Number == room.Number))
                throw new DistributionException("Room " + room.Number + " already exists");
            if (room.Number < 0 || room.Number > 999)
                throw new DistributionException(room.Number + " is not a valid room number");
            if (room.Capacity < 1 || room.Capacity > 999)
                throw new DistributionException(room.Capacity + " is not a valid room capacity");
            else
            {
                _rooms.Update(room);
                await _context.SaveChangesAsync(cancellationToken);
                return room;
            }
        }

        public async Task<ushort> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            if (!_rooms.Any(r => r.Id == id))
                throw new DistributionException("Invalid room");
            else
            {
                Room room = await GetById(id, cancellationToken);
                _rooms.Remove(room);
                await _context.SaveChangesAsync(cancellationToken);
                return room.Number;
            }
        }
    }
}
