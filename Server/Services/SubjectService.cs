using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using System.Threading;

namespace StudentsDistribution.Server.Services
{

    public class SubjectService
    {
        private readonly AppDbContext _context;
        private readonly DbSet<Subject> _subjects;
        private readonly DbSet<Room> _rooms;
        public SubjectService(AppDbContext context)
        {

            _context = context;
            _subjects = context.Subjects;
            _rooms = context.Rooms;
        }

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken)
        {
            return await _subjects.Include(s => s.Students).ToListAsync(cancellationToken);
}

        public async Task DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
            Subject subject = await _subjects.Include(s => s.Students)
                .SingleOrDefaultAsync(s => s.id == subjectId, cancellationToken);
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
