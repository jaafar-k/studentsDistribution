using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

namespace StudentsDistribution.Server.Services
{
    public class StudentService
    {

        private readonly AppDbContext _context;
        private readonly DbSet<Student> _students;
        private readonly DbSet<Subject> _subjects;
        private readonly DbSet<Room> _rooms;


        public StudentService(AppDbContext context)
        {
            _context = context;
            _students = _context.Students;
            _subjects = _context.Subjects;
            _rooms = _context.Rooms;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }
        public async Task<IEnumerable<Student>> GetAllAsync()
        {
            var students = _students.AsNoTracking().AsQueryable();
            await students.ForEachAsync(async s =>
            {
                s.Subjects = _subjects.Where(subject => subject.Students.Contains(s)).ToList();
                s.Room = await _rooms.FirstOrDefaultAsync(r => r.Students.Contains(s));
            });
            return students;
        }

        public IEnumerable<Student> GetByRoom(Room room)
            => _students.Where(s => s.Room == room).AsEnumerable();

        public IList<Student> GetBySubject(Subject subject)
            => _students.Where(s => s.Subjects.Contains(subject)).ToList();

        public async Task AddFromFiles(IList<UploadResult> files)
        {
            foreach (var file in files)
            {
                if (!string.IsNullOrEmpty(file.Path))
                    await addFromFile(new(file.Path));
                else continue;
            }
        }
        public async Task<Student> AddStudentAsync(Student student)
        {
            await _students.AddAsync(student);
            await _context.SaveChangesAsync();
            return student;
        }
        public async Task<Subject> AddSubjectAsync(Subject subject)
        {
            await _subjects.AddAsync(subject);
            await _context.SaveChangesAsync();
            return subject;
        }
        public async Task<Student> UpdateStudentSubjectsAsync(Student student, Subject subject)
        {
            student.Subjects.Add(subject);
            await _context.SaveChangesAsync();
            return student;
        }
        public async Task<Subject> UpdateSubjectStudentsAsync(Student student, Subject subject)
        {
            subject.Students.Add(student);
            await _context.SaveChangesAsync();
            return subject;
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
                                _ = string.IsNullOrEmpty(firstLanguageSubject.EnglishName) ? firstLanguageSubject.EnglishName = cellValue : firstLanguageSubject.FrenchName = cellValue;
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
