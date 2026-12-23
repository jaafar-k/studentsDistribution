using Microsoft.EntityFrameworkCore;

using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Resources;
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
                ?? throw new DistributionException(Messages.Get("RoomNotFound"));

        // Distribution needs total seats >= the student count of the subject being distributed
        public async Task<RoomCapacitySummary> GetCapacitySummaryAsync(CancellationToken cancellationToken)
        {
            var rooms = await _rooms.GroupBy(r => 1)
                .Select(g => new { Count = g.Count(), Seats = g.Sum(r => (int)r.Capacity) })
                .SingleOrDefaultAsync(cancellationToken);

            var largest = await _context.Subjects
                .Select(s => new { s.EnglishName, s.FrenchName, Students = s.Students.Count })
                .OrderByDescending(s => s.Students).ThenBy(s => s.EnglishName)
                .FirstOrDefaultAsync(cancellationToken);

            return new RoomCapacitySummary
            {
                RoomCount = rooms?.Count ?? 0,
                TotalSeats = rooms?.Seats ?? 0,
                LargestSubjectEnglishName = largest?.EnglishName,
                LargestSubjectFrenchName = largest?.FrenchName,
                LargestSubjectStudents = largest?.Students ?? 0
            };
        }

        public async Task<Room> AddRoomAsync(Room room, CancellationToken cancellationToken)
        {
            if (_rooms.Any(r => r.Number == room.Number))
                throw new DistributionException(Messages.Get("RoomAlreadyExists", room.Number));
            if (room.Number < 0 || room.Number > 999)
                throw new DistributionException(Messages.Get("InvalidRoomNumber", room.Number));
            if (room.Capacity < 1 || room.Capacity > 999)
                throw new DistributionException(Messages.Get("InvalidRoomCapacity", room.Capacity));
            else
            {
                await _rooms.AddAsync(room, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
                return room;
            }
        }

        // Existing numbers in the range are skipped; fails only when nothing is left to add
        public async Task<RoomRangeResult> AddRoomsAsync(RoomRangeRequest request, CancellationToken cancellationToken)
        {
            if (request.From < 1 || request.From > RoomRangeRequest.MaxNumber)
                throw new DistributionException(Messages.Get("InvalidRoomNumber", request.From));
            if (request.To < 1 || request.To > RoomRangeRequest.MaxNumber)
                throw new DistributionException(Messages.Get("InvalidRoomNumber", request.To));
            if (request.From > request.To)
                throw new DistributionException(Messages.Get("InvalidRoomRange", request.From, request.To));
            if (request.To - request.From + 1 > RoomRangeRequest.MaxRooms)
                throw new DistributionException(Messages.Get("TooManyRooms", RoomRangeRequest.MaxRooms));
            if (request.Capacity < 1 || request.Capacity > RoomRangeRequest.MaxCapacity)
                throw new DistributionException(Messages.Get("InvalidRoomCapacity", request.Capacity));

            ushort from = (ushort)request.From, to = (ushort)request.To;
            var existing = (await _rooms.Where(r => r.Number >= from && r.Number <= to)
                .Select(r => r.Number)
                .ToListAsync(cancellationToken)).ToHashSet();

            var added = Enumerable.Range(from, to - from + 1)
                .Select(n => (ushort)n)
                .Where(n => !existing.Contains(n))
                .Select(n => new Room { Number = n, Capacity = (ushort)request.Capacity })
                .ToList();

            if (added.Count == 0)
                throw new DistributionException(from == to
                    ? Messages.Get("RoomAlreadyExists", from)
                    : Messages.Get("RoomsAlreadyExist", from, to));

            _rooms.AddRange(added);
            await _context.SaveChangesAsync(cancellationToken);

            return new RoomRangeResult
            {
                Added = added.Select(r => r.AsViewModel()).ToList(),
                Skipped = existing.Order().ToList()
            };
        }

        // One query: the subjects seated in the room and the number of students seated there
        public async Task<RoomUsage> GetUsageAsync(int id, CancellationToken cancellationToken)
        {
            // Distinct/Sum run in memory: inside the projection they need APPLY, which SQLite lacks
            var room = await _rooms.Where(r => r.Id == id)
                .Select(r => new
                {
                    Distributions = r.Distributions!.Select(d => new { SubjectId = d.Subject.Id, Students = d.Students.Count }).ToList()
                })
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new DistributionException(Messages.Get("RoomNotFound"));

            return new RoomUsage
            {
                SubjectIds = room.Distributions.Select(d => d.SubjectId).Distinct().ToList(),
                StudentCount = room.Distributions.Sum(d => d.Students)
            };
        }

        public async Task<Room> UpdateRoomAsync(Room room, CancellationToken cancellationToken)
        {
            if (_rooms.Where(r => r.Id != room.Id).Any(r => r.Number == room.Number))
                throw new DistributionException(Messages.Get("RoomAlreadyExists", room.Number));
            if (room.Number < 0 || room.Number > 999)
                throw new DistributionException(Messages.Get("InvalidRoomNumber", room.Number));
            if (room.Capacity < 1 || room.Capacity > 999)
                throw new DistributionException(Messages.Get("InvalidRoomCapacity", room.Capacity));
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
                throw new DistributionException(Messages.Get("InvalidRoom"));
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
