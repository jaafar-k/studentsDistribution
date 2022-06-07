using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using OfficeOpenXml;

using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Services
{

    public class SubjectService
    {
        private readonly IWebHostEnvironment _environment;

        private readonly AppDbContext _context;
        private readonly DbSet<Subject> _subjects;
        private readonly DbSet<Student> _students;
        private readonly DbSet<Distribution> _distributions;
        private readonly DbSet<Room> _rooms;

        public SubjectService(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _subjects = context.Subjects;
            _distributions = context.Distributions;
            _students = context.Students;
            _rooms = context.Rooms;
            _environment = environment;
        }

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken)
            => await _subjects.Include(s => s.Distributions)
                              .ThenInclude(d => d.Room)
                              .Include(s => s.Distributions)
                              .ThenInclude(d => d.Students)
                              .Include(s => s.Students)
                              .AsNoTracking()
                              .OrderBy(s => s.Semester)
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

        public FileStreamResult ExportToExcel()
        {
            int semesterIncrement = 0, colIncrement = 2, subjectIncrement = 0;

            var semesters = _subjects.Select(s => s.Semester)
                .Distinct()
                .OrderBy(s => s);

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var excel = new ExcelPackage();
            var worksheet = excel.Workbook.Worksheets.Add("Distribution");

            foreach (var semester in semesters)
            {
                subjectIncrement = 0;
                worksheet.Cells[1 + semesterIncrement, 1].Value = semester;
                worksheet.Cells[1 + semesterIncrement, 1].Style.Font.Bold = true;
                //worksheet.Cells[1 + semesterIncrement, 1].Style.Fill.BackgroundColor.SetColor(Color.AliceBlue);
                worksheet.Cells[2 + semesterIncrement, 1].Value = "Subject";
                var semesterSubjects = _subjects
                    .Include(s => s.Distributions).ThenInclude(d => d.Room)
                    .Include(s => s.Distributions).ThenInclude(d => d.Students)
                    .Where(s => s.Semester.ToLower() == semester.ToLower());

                var rooms = semesterSubjects
                    .SelectMany(s => s.Distributions.Select(d => d.Room))
                    .Distinct()
                    .OrderBy(r => r.Number);

                foreach (var room in rooms)
                {
                    worksheet.Cells[2 + semesterIncrement, colIncrement].Value = "Room " + room.Number;
                    colIncrement++;
                }
                foreach (var subject in semesterSubjects)
                {
                    colIncrement = 2;
                    var distributions = subject.Distributions;
                    //var rooms = subject.Distributions.Select(d => d.Room);
                    worksheet.Cells[3 + semesterIncrement + subjectIncrement, 1].Value = subject.EnglishName;

                    foreach (var distribution in distributions)
                    {
                        worksheet.Cells[3 + semesterIncrement + subjectIncrement, colIncrement].Value = distribution.Students.Count;
                        colIncrement++;
                    }
                    subjectIncrement++;
                }
                semesterIncrement += semesterSubjects.Count() + 3;
            }

            var directory = Path.Combine(_environment.ContentRootPath, _environment.EnvironmentName, "unsafe_uploads");
            var filename = "export_" + DateTime.Now.ToString() + ".xlsx";
            var path = Path.Combine(directory, filename);

            try
            {
                excel.SaveAs(path);
            }
            catch (Exception ex)
            {
                throw new DistributionException("Failed to save file");
            }
            var stream = File.OpenRead(path);

            return new FileStreamResult(stream, "application/vnd.ms-excel")
            {
                FileDownloadName = Path.GetFileName(path) 
            };
        }
    }
}