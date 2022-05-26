using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;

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

        public async Task<Student> GetByIdAsync(int studentId, CancellationToken cancellationToken)
            => await _students.AsNoTracking().SingleOrDefaultAsync(s => s.Id == studentId, cancellationToken);
    }
}
