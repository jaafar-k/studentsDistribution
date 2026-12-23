using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Services
{
    public class StudentService
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Student> _students;

        public StudentService(AppDbContext context)
        {
            _context = context;
            _students = _context.Students;
        }

        public IEnumerable<Student> GetAllAsync()
            => _students.AsNoTracking().AsQueryable();

        public const int SeatColumns = SeatLayout.Columns;

        public async Task<List<StudentRoomsViewModel>> GetWithRoomsAsync(CancellationToken cancellationToken)
        {
            // Flat left joins (one row per student and subject): SQLite can't run nested correlated collections (no APPLY)
            var rows = await (
                from s in _students.AsNoTracking()
                from sub in s.Subjects.DefaultIfEmpty()
                from d in s.Distributions.Where(d => d.Subject.Id == sub.Id).DefaultIfEmpty()
                orderby s.Name, s.Id, sub.EnglishName
                select new
                {
                    s.Id,
                    s.Name,
                    s.Language,
                    SubjectId = (int?)sub.Id,
                    SubjectEnglishName = sub.EnglishName,
                    SubjectFrenchName = sub.FrenchName,
                    DistributionId = (int?)d.Id,
                    Room = (int?)d.Room.Number,
                    d.Seats,
                    // Position in the default layout, which lists the room's students by id
                    Rank = d == null ? 0 : d.Students.Count(o => o.Id < s.Id)
                }).ToListAsync(cancellationToken);

            return rows.GroupBy(r => r.Id).Select(g => new StudentRoomsViewModel
            {
                Id = g.Key,
                Name = g.First().Name,
                Language = g.First().Language,
                Subjects = g.Where(r => r.SubjectId.HasValue).Select(r =>
                {
                    int? seat = null;
                    if (r.DistributionId.HasValue)
                    {
                        // Saved layouts always contain every student of the room (validated on save)
                        int saved = r.Seats?.IndexOf(r.Id) ?? -1;
                        seat = saved >= 0 ? saved : r.Rank * 2;
                    }
                    return new StudentSubjectRoomViewModel
                    {
                        SubjectId = r.SubjectId!.Value,
                        SubjectEnglishName = r.SubjectEnglishName ?? "",
                        SubjectFrenchName = r.SubjectFrenchName ?? "",
                        DistributionId = r.DistributionId,
                        Room = r.Room,
                        SeatRow = seat / SeatColumns + 1,
                        SeatColumn = seat % SeatColumns + 1
                    };
                }).ToList()
            }).ToList();
        }

        public async Task<Student> GetByIdAsync(int studentId, CancellationToken cancellationToken)
            => await _students.AsNoTracking().SingleOrDefaultAsync(s => s.Id == studentId, cancellationToken);
    }
}
