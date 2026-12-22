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

        public async Task<Distribution> GetByIdAsync(int id, CancellationToken cancellationToken)
            => await _distributions
                                    .Include(d => d.Subject)
                                    .Include(d => d.Room)
                                    .Include(d => d.Students)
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
        
        public async Task<List<Distribution>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
            => await _distributions.Include(d => d.Subject)
                                   .Include(d => d.Room)
                                   .Include(d => d.Students)
                                   .Where(d => d.Subject.Id == subjectId)
                                   .ToListAsync(cancellationToken);

        public async Task<List<Distribution>> DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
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

            var distributions = replaceDistributions(subject, rooms);

            await _context.SaveChangesAsync(cancellationToken);

            return distributions;
        }

        public async Task<int> DistributeAllAsync(CancellationToken cancellationToken)
        {
            var rooms = await _rooms.OrderBy(r => r.Number).ToListAsync(cancellationToken);
            // Old distributions' student links are removed by the database cascade, so they aren't loaded
            var subjects = await _subjects.Include(s => s.Students)
                                          .Include(s => s.Distributions)
                                          .AsSplitQuery()
                                          .ToListAsync(cancellationToken);

            int totalCapacity = rooms.Sum(r => r.Capacity);
            if (totalCapacity == 0)
                throw new NoEmptyRoomsExeption();

            // The largest subject's shortage is the number of seats that fixes every subject
            var largest = subjects.MaxBy(s => s.Students.Count);
            if (largest is not null && largest.Students.Count > totalCapacity)
                throw new NotEnoughCapacityExeption(largest.Students.Count - totalCapacity, largest.EnglishName);

            foreach (var subject in subjects)
                replaceDistributions(subject, rooms);

            await _context.SaveChangesAsync(cancellationToken);

            return subjects.Count;
        }

        // Fills rooms in order, students grouped by language; capacity must already be validated
        private List<Distribution> replaceDistributions(Subject subject, List<Room> rooms)
        {
            List<Distribution> distributions = new();

            // Old rows must be deleted explicitly; Distribution has a required Subject FK.
            _distributions.RemoveRange(subject.Distributions);
            subject.Distributions.Clear();

            var students = subject.Students.OrderBy(s => s.Language).ThenBy(s => s.Id).ToList();
            int studentsCount = students.Count;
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

            _distributions.AddRange(distributions);

            return distributions;
        }
    }
}
