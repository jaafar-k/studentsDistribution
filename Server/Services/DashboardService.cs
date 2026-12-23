using Microsoft.EntityFrameworkCore;

using StudentsDistribution.Server.Data;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Services
{
    public class DashboardService
    {
        private readonly AppDbContext _context;

        public DashboardService(AppDbContext context)
            => _context = context;

        public async Task<DashboardViewModel> GetAsync(CancellationToken cancellationToken)
        {
            var languages = await _context.Students
                .GroupBy(s => s.Language)
                .Select(g => new { Language = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            var rooms = await _context.Rooms
                .GroupBy(r => 1)
                .Select(g => new { Count = g.Count(), Seats = g.Sum(r => (int)r.Capacity) })
                .SingleOrDefaultAsync(cancellationToken);

            var subjects = await _context.Subjects
                .AsNoTracking()
                .OrderBy(s => s.Semester).ThenBy(s => s.EnglishName ?? s.FrenchName)
                .Select(s => new DashboardSubjectViewModel
                {
                    Id = s.Id,
                    EnglishName = s.EnglishName ?? "",
                    FrenchName = s.FrenchName ?? "",
                    Semester = s.Semester ?? "",
                    StudentCount = s.Students.Count,
                    Distributions = s.Distributions
                        .OrderBy(d => d.Room.Number)
                        .Select(d => new DashboardDistributionViewModel
                        {
                            Id = d.Id,
                            RoomNumber = d.Room.Number,
                            EnglishCount = d.Students.Count(st => st.Language == "EN"),
                            FrenchCount = d.Students.Count(st => st.Language == "FR")
                        })
                        .ToList()
                })
                .ToListAsync(cancellationToken);

            int seatCount = rooms?.Seats ?? 0;
            foreach (var subject in subjects)
            {
                subject.ExceedsSeats = subject.StudentCount > seatCount;
                subject.NeedsDistribution = subject.StudentCount > 0 && !subject.ExceedsSeats
                                            && subject.Distributions.Count == 0;
            }

            return new DashboardViewModel
            {
                SubjectCount = subjects.Count,
                StudentCount = languages.Sum(l => l.Count),
                EnglishStudentCount = languages.Where(l => l.Language == "EN").Sum(l => l.Count),
                FrenchStudentCount = languages.Where(l => l.Language == "FR").Sum(l => l.Count),
                RoomCount = rooms?.Count ?? 0,
                SeatCount = seatCount,
                Subjects = subjects
            };
        }
    }
}
