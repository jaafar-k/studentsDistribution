using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;
using StudentsDistribution.Shared.Exeptions;
using System.Text.RegularExpressions;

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

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken) => await _subjects.Include(s => s.Rooms).Include(s => s.Students).ToListAsync(cancellationToken);

        public IList<Subject> GetByStudent(Student student)
        {
            var subjects = _subjects.Where(s => s.Students.Contains(student));
            return subjects.ToList();
        }

        public async Task DistrubuteAsync(int subjectId, CancellationToken cancellationToken)
        {
            Subject subject = await _subjects.Include(s => s.Students).ThenInclude(s => s.Room)
                .SingleOrDefaultAsync(s => s.Id == subjectId, cancellationToken);
            List<Room> emptyRooms = await _rooms.Include(r => r.Subject).Include(r => r.Students).Where(r => r.Subject == null).ToListAsync(cancellationToken: cancellationToken);
            if (emptyRooms.Count == 0)
                throw new NoEmptyRoomsExeption();
            var emptyRoomsCapacity = emptyRooms.Sum(r => r.Capacity);
            var studentsCount = subject.Students.Count;
            double studentsToRoomRatio = (double)studentsCount / (double)emptyRoomsCapacity;
            if (studentsToRoomRatio <= 1.1 && studentsToRoomRatio > 1)
                throw new NotEnoughCapacityExeption(studentsCount - emptyRoomsCapacity);
            else if (studentsToRoomRatio > 1.1)
                throw new NoEmptyRoomsExeption();
            if (studentsToRoomRatio <= 1)
                foreach (Room room in emptyRooms)
                {
                    var students = subject.Students.FindAll(s => s.Room is null);
                    if (room.Subject is null)
                    {
                        if (students.Count > 0)
                        {
                            room.Subject = subject;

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
                    }
                }
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task AddFromFiles(IList<UploadResult> files)
        {
            _subjects.RemoveRange(_subjects.ToList());
            _students.RemoveRange(_students.ToList());
            await _rooms.ForEachAsync(r =>
            {
                r.Students.Clear();
                r.Subject = null;
            });
            foreach (var file in files)
            {
                if (!string.IsNullOrEmpty(file.Path))
                    await addFromFile(new(file.Path));
                else continue;
            }
        }

        private async Task addFromFile(FileInfo file)
        {
            using var package = new ExcelPackage(file);
            var sheets = package.Workbook.Worksheets;

            Regex languageRegex = new(@"(?<=\().+?(?=\))");
            Regex subMajorRegex = new(@"[^)]*$");
            Regex letterRegex = new("[a-zA-Z]");
            Regex numberRegex = new(@"\d+");

            string semester, language, subMajor;
            string letterAddress, numberAddress;

            List<Student> students = new();
            List<Subject> subjects = new();

            foreach (var sheet in sheets)
            {
                semester = sheet.Name.Split('(')[0].Trim();
                language = languageRegex.Match(sheet.Name).Value.Trim();
                subMajor = semester.ToLower() == "s6" ? subMajorRegex.Match(sheet.Name).Value.Trim() : "NA";

                foreach (var cell in sheet.Cells)
                {
                    letterAddress = letterRegex.Match(cell.Address).Value;
                    numberAddress = numberRegex.Match(cell.Address).Value;
                    if (cell.Value is not null)
                    {
                        string cellValue = cell.Value.ToString().Trim();
                        if (numberAddress == "1")
                        {
                            var firstLanguageSubject = subjects.SingleOrDefault(s => s.Semester == semester && s.Address == letterAddress);
                            if (firstLanguageSubject is null)
                            {
                                Subject subject = new()
                                {
                                    Address = letterAddress,
                                    Semester = semester
                                };
                                _ = language == "EN" ? subject.EnglishName = cellValue : subject.FrenchName = cellValue;
                                subjects.Add(subject);
                            }
                            else
                            {
                                _ = string.IsNullOrEmpty
                                    (firstLanguageSubject.EnglishName) ?
                                    firstLanguageSubject.EnglishName = cellValue :
                                    firstLanguageSubject.FrenchName = cellValue;
                            }
                        }
                        else
                        {
                            var student = students
                                .SingleOrDefault(s => s.Name == cellValue);

                            if (student is null)
                            {
                                student = new(cellValue, language);
                                students.Add(student);
                            }

                            var subject = subjects
                                .SingleOrDefault(s => s.Address == letterAddress
                                            && s.Semester == semester);
                            students.SingleOrDefault(s => s == student).Subjects.Add(subject);
                            subjects.SingleOrDefault(s => s == subject).Students.Add(student);
                        }
                    }
                }
            }
            await _students.AddRangeAsync(students);
            await _subjects.AddRangeAsync(subjects);
            await _context.SaveChangesAsync();
        }
    }
}
