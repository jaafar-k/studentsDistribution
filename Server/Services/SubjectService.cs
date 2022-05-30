using Microsoft.CodeAnalysis;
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
        private readonly DbSet<Student> _students;
        private readonly DbSet<Distribution> _distributions;

        public SubjectService(AppDbContext context)
        {
            _context = context;
            _subjects = context.Subjects;
            _students = context.Students;
            _distributions = context.Distributions;
        }

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken)
            => await _subjects.Include(s => s.Distributions)
                                      .ThenInclude(d => d.Room)
                                      .Include(s => s.Distributions)
                                      .ThenInclude(d => d.Students)
                                      .Include(s => s.Students)
                                      .AsNoTracking()
                                      .ToListAsync(cancellationToken);

        public async Task AddFromFiles(IList<UploadResult> files)
        {
            _subjects.RemoveRange(_subjects.ToList());
            _students.RemoveRange(_students.ToList());
            _distributions.RemoveRange(_distributions.ToList());

            foreach (var file in files)
            {
                if (!string.IsNullOrEmpty(file.Path))
                {
                    await addFromFile(new(file.Path));
                }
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
