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
                                    .SingleOrDefaultAsync(d => d.Id == id, cancellationToken);
        
        public async Task<List<Distribution>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken)
            => await _distributions.Include(d => d.Subject)
                                   .Include(d => d.Room)
                                   .Include(d => d.Students)
                                   .Where(d => d.Subject.Id == subjectId)
                                   .ToListAsync(cancellationToken);

        public async Task<List<Distribution>> DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
            List<Distribution> distributions = new();
            IEnumerable<Student> distributedStudents, studentsToDistribute;

            var subject = await _subjects.Include(s => s.Students)
                .Include(s => s.Distributions).ThenInclude(d => d.Students)
                .SingleOrDefaultAsync(s => s.Id == subjectId, cancellationToken);

            subject.Distributions.RemoveRange(0, subject.Distributions.Count);

            var rooms = _rooms.ToList();

            if (rooms.Count == 0)
            {
                throw new NoEmptyRoomsExeption();
            }

            double totalCapacity, studentsCount, studentsToRoomRatio;
            totalCapacity = rooms.Sum(r => r.Capacity);
            studentsCount = subject.Students.Count;
            studentsToRoomRatio = studentsCount / totalCapacity;

            if (studentsToRoomRatio <= 1.1 && studentsToRoomRatio > 1)
            {
                throw new NotEnoughCapacityExeption((int)(studentsCount - totalCapacity));
            }
            else if (studentsToRoomRatio > 1.1)
            {
                throw new NoEmptyRoomsExeption();
            }
            else if (studentsToRoomRatio <= 1)
            {
                foreach (var room in rooms)
                {
                    distributedStudents = subject.Distributions.SelectMany(d => d.Students);

                    studentsToDistribute = subject.Students.Where(s => !distributedStudents.Contains(s))
                        .OrderBy(s => s.Language);

                    if (studentsToDistribute.Count() > 0)
                    {
                        Distribution distribution;
                        if (room.Capacity <= studentsToDistribute.Count())
                        {
                            distribution = new(
                                subject,
                                room,
                                studentsToDistribute.Take(room.Capacity).ToList());
                            distributions.Add(distribution);
                            subject.Distributions.Add(distribution);
                        }
                        else if (room.Capacity > studentsToDistribute.Count())
                        {
                            distribution = new(
                                subject,
                                room,
                                studentsToDistribute.ToList());
                            distributions.Add(distribution);
                            subject.Distributions.Add(distribution);

                        }
                    }
                }
            }
            await _distributions.AddRangeAsync(distributions, cancellationToken);
            _subjects.Update(subject);

            await _context.SaveChangesAsync(cancellationToken);

            return distributions.ToList();
        }
    }
}
