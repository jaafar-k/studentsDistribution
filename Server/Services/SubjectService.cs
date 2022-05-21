using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared.Exeptions;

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

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken) => await _subjects.Include(s => s.Students).ToListAsync(cancellationToken);

        public IList<Subject> GetByStudent(Student student)
        {
            var subjects = _subjects.Where(s => s.Students.Contains(student));
            return subjects.ToList();
        }

        public async Task DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
            Subject subject = await _subjects.Include(s => s.Students).ThenInclude(s => s.Room)
                .SingleOrDefaultAsync(s => s.Id == subjectId, cancellationToken);
            List<Student> students = subject.Students.FindAll(s => s.Room is null);
            List<Room> emptyRooms = await _rooms.Include(r => r.Students).Where(r => r.Subject == null).ToListAsync(cancellationToken: cancellationToken);
            if (emptyRooms.Count == 0)
                throw new NoEmptyRoomsExeption();
            var emptyRoomsCapacity = emptyRooms.Sum(r => r.Capacity);
            var studentsCount = subject.Students.Count;
            double studentsToRoomRatio = (double)studentsCount / (double)emptyRoomsCapacity;
            if (studentsToRoomRatio <= 1.1&&studentsToRoomRatio >1)
                throw new NotEnoughCapacityExeption(studentsCount - emptyRoomsCapacity);
            else if (studentsToRoomRatio > 1.1)
                throw new NoEmptyRoomsExeption();
            if (studentsToRoomRatio <= 1)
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
