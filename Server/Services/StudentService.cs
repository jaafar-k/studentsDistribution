using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;
using System.Text.RegularExpressions;

namespace StudentsDistribution.Server.Services
{
    public class StudentService
    {

        private readonly AppDbContext _context;
        private readonly DbSet<Student> _students;
        private readonly DbSet<Subject> _subjects;
        public StudentService(AppDbContext context)
        {
            _context = context;
            _students = _context.Students;
            _subjects = _context.Subjects;
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }
        public IEnumerable<Student> GetAll() => _students.Include(s => s.Subjects).AsEnumerable();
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

        public async Task seedStudents(FileInfo file)
        {
            using (var package = new ExcelPackage(file))
            {
                string semester;
                string language;
                string subMajor;
                List<Student> students = new();
                List<Subject> subjects = new();
                foreach (ExcelWorksheet sheet in package.Workbook.Worksheets)
                {
                    Regex languageRegex = new(@"(?<=\().+?(?=\))");
                    Regex subMajorRegex = new(@"[^)]*$");
                    semester = sheet.Name.Split('(')[0];
                    language = languageRegex.Match(sheet.Name).Value;
                    subMajor = semester.ToLower() == "s6" ? subMajorRegex.Match(sheet.Name).Value : "NA";
                    List<string> cellAddressLetter = new();
                    List<string> cellAddressNumber = new();
                    var colCount = sheet.Columns.EndColumn; ;
                    Console.WriteLine($"Col Count : {colCount} Sheet of Semester : {semester} and language : {language} with subMajor : {subMajor}");
                    foreach (var cell in sheet.Cells)
                    {
                        Regex letterRegex = new("[a-zA-Z]");
                        Regex numberRegex = new(@"\d+");
                        string letterAddress = letterRegex.Match(cell.Address).Value;
                        string NumberAddress = numberRegex.Match(cell.Address).Value;
                        if (cell.Value is not null)
                        {
                            string strundentName = cell.Value.ToString().Trim();
                            if (NumberAddress == "1")
                                subjects.Add(new(letterAddress, strundentName, language, semester));
                            else
                            {
                                Student student =  students.Find(s => s.Name == strundentName);
                                if (student is null)
                                {
                                    student = new(strundentName, language);
                                    students.Add(student);
                                }
                                var subject = subjects.Find(s => s.Address == letterAddress && s.Semester == semester && s.Language == language);
                                students.Find(s => s == student).Subjects.Add(subject);
                                subjects.Find(s => s == subject).Students.Add(student);
                                //await UpdateStudentSubjectsAsync(student, subject);
                                //await UpdateSubjectStudentsAsync(student, subject);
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
}
