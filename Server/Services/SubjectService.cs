using System.Text.RegularExpressions;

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
        private readonly AppDbContext _context;
        private readonly DbSet<Subject> _subjects;
        private readonly DbSet<Student> _students;
        private readonly DbSet<Distribution> _distributions;

        public SubjectService(AppDbContext context)
        {
            _context = context;
            _subjects = context.Subjects;
            _distributions = context.Distributions;
            _students = context.Students;
        }

        public async Task<IList<Subject>> GetAll(CancellationToken cancellationToken)
            => await _subjects.Include(s => s.Distributions)
                              .ThenInclude(d => d.Room)
                              .Include(s => s.Distributions)
                              .ThenInclude(d => d.Students)
                              .Include(s => s.Students)
                              .OrderBy(s => s.Semester)
                              .AsNoTracking()
                              .ToListAsync(cancellationToken);

        public async Task AddFromFiles(IList<UploadResult> files, CancellationToken cancellationToken)
        {
            List<string> errors = new();
            List<Student> students = new();
            List<Subject> subjects = new();

            // Parse and validate every file before touching existing data
            foreach (var file in files)
                readFile(file, students, subjects, errors);

            if (errors.Count > 0)
                throw new DistributionException(formatErrors(errors));

            _distributions.RemoveRange(_distributions.ToList());
            _subjects.RemoveRange(_subjects.ToList());
            _students.RemoveRange(_students.ToList());

            await _students.AddRangeAsync(students, cancellationToken);
            await _subjects.AddRangeAsync(subjects, cancellationToken);

            // Single SaveChanges is one transaction: existing data survives a failure
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                throw new DistributionException("Import failed. No data was changed.\nCould not save the imported data: "
                    + (ex.InnerException?.Message ?? ex.Message));
            }
        }

        private static string formatErrors(List<string> errors)
        {
            const int maxShown = 10;
            var message = "Import failed. No data was changed.\n" + string.Join("\n", errors.Take(maxShown));
            if (errors.Count > maxShown)
                message += $"\n...and {errors.Count - maxShown} more.";
            return message;
        }

        // Returns null when the file is not a readable .xlsx workbook
        private static ExcelPackage? openPackage(string path)
        {
            ExcelPackage? package = null;
            try
            {
                package = new ExcelPackage(new FileInfo(path));
                _ = package.Workbook.Worksheets.Count;
                return package;
            }
            catch (Exception)
            {
                package?.Dispose();
                return null;
            }
        }

        private static void readFile(UploadResult file, List<Student> allStudents, List<Subject> allSubjects, List<string> errors)
        {
            var fileName = $"\"{file.FileName}\"";

            using var package = openPackage(file.Path!);
            if (package is null)
            {
                errors.Add($"{fileName}: not a valid Excel (.xlsx) file.");
                return;
            }

            var sheets = package.Workbook.Worksheets;
            if (sheets.Count == 0)
            {
                errors.Add($"{fileName}: workbook has no sheets.");
                return;
            }

            Regex languageRegex = new(@"(?<=\().+?(?=\))");
            Regex subMajorRegex = new(@"[^)]*$");
            Regex letterRegex = new("[a-zA-Z]+");
            Regex numberRegex = new(@"\d+");

            string semester, language, subMajor;
            string letterAddress, numberAddress;

            List<Student> students = new();
            List<Subject> subjects = new();

            foreach (var sheet in sheets)
            {
                var sheetLabel = $"{fileName}, sheet \"{sheet.Name}\"";

                semester = sheet.Name.Split('(')[0].Trim();
                language = languageRegex.Match(sheet.Name).Value.Trim().ToUpperInvariant();
                subMajor = semester.ToLower() == "s6" ? subMajorRegex.Match(sheet.Name).Value.Trim() : "NA";

                if (semester.Length == 0 || (language != "EN" && language != "FR"))
                {
                    errors.Add($"{sheetLabel}: sheet name must look like \"S1 (EN)\" or \"S1 (FR)\".");
                    continue;
                }
                if (sheet.Dimension is null)
                {
                    errors.Add($"{sheetLabel}: sheet is empty.");
                    continue;
                }

                foreach (var cell in sheet.Cells)
                {
                    letterAddress = letterRegex.Match(cell.Address).Value;
                    numberAddress = numberRegex.Match(cell.Address).Value;
                    if (cell.Value is not null)
                    {
                        string cellValue = cell.Value.ToString()!.Trim();
                        if (cellValue.Length == 0)
                            continue;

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
                            if (subject is null)
                            {
                                errors.Add($"{sheetLabel}, cell {cell.Address}: student \"{cellValue}\" is in a column with no subject name in {letterAddress}1.");
                                continue;
                            }

                            // Same name listed twice under one subject
                            if (!student.Subjects.Contains(subject))
                            {
                                student.Subjects.Add(subject);
                                subject.Students.Add(student);
                            }
                        }
                    }
                }
            }

            if (subjects.Count == 0)
                errors.Add($"{fileName}: no subject names found in row 1.");
            if (students.Count == 0)
                errors.Add($"{fileName}: no students found below row 1.");

            foreach (var subject in subjects)
            {
                if (string.IsNullOrEmpty(subject.EnglishName))
                    errors.Add($"{fileName}, semester {subject.Semester}: subject in column {subject.Address} (\"{subject.FrenchName}\") has no English name. Add it in cell {subject.Address}1 of the \"{subject.Semester} (EN)\" sheet.");
                if (string.IsNullOrEmpty(subject.FrenchName))
                    errors.Add($"{fileName}, semester {subject.Semester}: subject in column {subject.Address} (\"{subject.EnglishName}\") has no French name. Add it in cell {subject.Address}1 of the \"{subject.Semester} (FR)\" sheet.");
            }

            allStudents.AddRange(students);
            allSubjects.AddRange(subjects);
        }

        public async Task<byte[]> ExportToExcelAsync(CancellationToken cancellationToken)
        {
            int semesterIncrement = 0, colIncrement = 2, subjectIncrement = 0;

            var subjects = await _subjects
                .Include(s => s.Distributions).ThenInclude(d => d.Room)
                .Include(s => s.Distributions).ThenInclude(d => d.Students)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var semesters = subjects
                .GroupBy(s => s.Semester)
                .OrderBy(g => g.Key);

            using var excel = new ExcelPackage();
            var worksheet = excel.Workbook.Worksheets.Add("Distribution");

            foreach (var semesterSubjects in semesters)
            {
                subjectIncrement = 0;
                worksheet.Cells[1 + semesterIncrement, 1].Value = semesterSubjects.Key;
                worksheet.Cells[1 + semesterIncrement, 1].Style.Font.Bold = true;
                //worksheet.Cells[1 + semesterIncrement, 1].Style.Fill.BackgroundColor.SetColor(Color.AliceBlue);
                worksheet.Cells[2 + semesterIncrement, 1].Value = "Subject";

                // No-tracking queries create a separate Room instance per distribution
                var rooms = semesterSubjects
                    .SelectMany(s => s.Distributions.Select(d => d.Room))
                    .DistinctBy(r => r.Id)
                    .OrderBy(r => r.Number);

                colIncrement = 2;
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

            return excel.GetAsByteArray();
        }
    }
}