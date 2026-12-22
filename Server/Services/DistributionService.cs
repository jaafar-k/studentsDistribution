using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Services
{
    public class DistributionService
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Distribution> _distributions;
        private readonly DbSet<Subject> _subjects;
        private readonly DbSet<Room> _rooms;

        public DistributionService(AppDbContext context)
        {
            _context = context;
            _distributions = context.Distributions;
            _subjects = context.Subjects;
            _rooms = context.Rooms;
        }

        public async Task<List<Distribution>> GetAllAsync(CancellationToken cancellationToken)
            => await _distributions.Include(d => d.Subject)
                                   .Include(d => d.Room)
                                   .Include(d => d.Students)
                                   .ToListAsync(cancellationToken);

        // Subject.Distributions (without students) lets the client tell how many rooms the subject uses
        public async Task<Distribution> GetByIdAsync(int id, CancellationToken cancellationToken)
            => await _distributions
                                    .Include(d => d.Subject).ThenInclude(s => s.Distributions)
                                    .Include(d => d.Room)
                                    .Include(d => d.Students.OrderBy(s => s.Id))
                                    .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
               ?? throw new DistributionException("Distribution not found");

        public async Task<List<int?>> SaveSeatsAsync(int id, List<int?>? seats, CancellationToken cancellationToken)
        {
            var distribution = await _distributions.Include(d => d.Students)
                                                   .SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
                ?? throw new DistributionException("Distribution not found");

            var studentIds = distribution.Students.Select(s => s.Id).ToHashSet();
            var seatedIds = seats?.Where(s => s.HasValue).Select(s => s!.Value).ToList() ?? new();

            // The chart has one seat per student plus one empty seat beside each
            if (seats is null || seats.Count < studentIds.Count || seats.Count > studentIds.Count * 2
                || seatedIds.Count != studentIds.Count || !studentIds.SetEquals(seatedIds))
                throw new DistributionException("Invalid seat layout");

            distribution.Seats = seats;
            await _context.SaveChangesAsync(cancellationToken);
            return seats;
        }

        // Clears the saved layout so the default arrangement is used again
        public async Task ResetSeatsAsync(int id, CancellationToken cancellationToken)
        {
            int updated = await _distributions.Where(d => d.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.Seats, (List<int?>?)null), cancellationToken);
            if (updated == 0)
                throw new DistributionException("Distribution not found");
        }

        // Seating charts of every room of a subject, ordered by room number, in one query
        public async Task<List<DistributionViewModel>> GetChartsBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
            => await _distributions.Where(d => d.Subject.Id == subjectId)
                .OrderBy(d => d.Room.Number)
                .Select(d => new DistributionViewModel
                {
                    Id = d.Id,
                    Subject = new SubjectViewModel
                    {
                        Id = d.Subject.Id,
                        Address = d.Subject.Address,
                        EnglishName = d.Subject.EnglishName,
                        FrenchName = d.Subject.FrenchName,
                        Semester = d.Subject.Semester
                    },
                    Room = new RoomViewModel { Id = d.Room.Id, Number = d.Room.Number, Capacity = d.Room.Capacity },
                    Students = d.Students.OrderBy(s => s.Id)
                        .Select(s => new StudentViewModel { Id = s.Id, Name = s.Name, Language = s.Language })
                        .ToList(),
                    Seats = d.Seats
                })
                .ToListAsync(cancellationToken);
        
        public async Task<List<Distribution>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
            => await _distributions.Include(d => d.Subject)
                                   .Include(d => d.Room)
                                   .Include(d => d.Students)
                                   .Where(d => d.Subject.Id == subjectId)
                                   .ToListAsync(cancellationToken);

        public async Task<List<Distribution>> DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
            List<Distribution> distributions = new();

            var subject = await _subjects.Include(s => s.Students)
                .Include(s => s.Distributions).ThenInclude(d => d.Students)
                .SingleOrDefaultAsync(s => s.Id == subjectId, cancellationToken);

            if (subject is null)
                throw new DistributionException("Subject not found");

            var rooms = await _rooms.OrderBy(r => r.Number).ToListAsync(cancellationToken);

            int totalCapacity = rooms.Sum(r => r.Capacity);
            int studentsCount = subject.Students.Count;

            if (totalCapacity == 0)
                throw new NoEmptyRoomsExeption();
            if (studentsCount > totalCapacity)
                throw new NotEnoughCapacityExeption(studentsCount - totalCapacity);

            // Old rows must be deleted explicitly; Distribution has a required Subject FK.
            _distributions.RemoveRange(subject.Distributions);
            subject.Distributions.Clear();

            var students = subject.Students.OrderBy(s => s.Language).ThenBy(s => s.Id).ToList();
            int placed = 0;

            foreach (var room in rooms)
            {
                if (placed >= studentsCount)
                    break;

                var roomStudents = students.GetRange(placed, Math.Min(room.Capacity, studentsCount - placed));
                if (roomStudents.Count == 0)
                    continue;
                placed += roomStudents.Count;

                Distribution distribution = new(subject, room, roomStudents);
                distributions.Add(distribution);
                subject.Distributions.Add(distribution);
            }

            await _distributions.AddRangeAsync(distributions, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            return distributions;
        }
    }
}
