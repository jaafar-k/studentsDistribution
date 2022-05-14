using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;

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

        public async Task Distrubute(int subjectId)
        {
            Subject subject = _subjects.Include(s => s.Students).SingleOrDefault(s => s.id == subjectId);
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
            await _context.SaveChangesAsync();
        }
    }

}
