using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using System.Collections.ObjectModel;
using System.Threading;

namespace StudentsDistribution.Server.Services
{

    public class SubjectService
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Subject> _subjects;
        private readonly DbSet<Room> _rooms;
        private readonly DbSet<Student> _students;

        public SubjectService(AppDbContext context)
        {

            _context = context;
            _subjects = context.Subjects;
            _rooms = context.Rooms;
            _students = context.Students;
        }

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken)
        {
            var subjects = _subjects.AsNoTracking().AsQueryable();
            await subjects.ForEachAsync(s =>
            {
                s.Students = _students.Where(student => student.Subjects.Contains(s)).ToList();
                s.Rooms = _rooms.Where(room => room.Subject == s).ToList();
            }, cancellationToken);
            return subjects.ToList();
        }

        public IList<Subject> GetByStudent(Student student)
        {
            var subjects = _subjects.Where(s => s.Students.Contains(student));
            return subjects.ToList();
        }

        public async Task DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
            Subject subject = await _subjects.Include(s => s.Students)
                .SingleOrDefaultAsync(s => s.Id == subjectId, cancellationToken);
            List<Student> students = subject.Students.FindAll(s => s.Room is null);
            foreach (Room room in _rooms)
            {
                if (room.Subject is null)
                {
                    room.Subject = subject;
                    if (students.Count > 0)
                        foreach (Student student in students)
                        {
                            if (!room.IsFull)
                            {
                                if (student.Room is null)
                                {
                                    student.Room = room;
                                    room.Students.Add(student);
                                }
                            }
                        }
                }

                room.Subject = subject;
            }
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

}
