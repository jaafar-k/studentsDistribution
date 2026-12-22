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

        public async Task<ImportPreview> PreviewFiles(IList<UploadResult> files, CancellationToken cancellationToken)
        {
            var parsed = parseFiles(files);

            // One round trip for all three counts
            var counts = await _context.Database.SqlQuery<DataCounts>($"""
                SELECT (SELECT COUNT(*) FROM Subjects) AS Subjects,
                       (SELECT COUNT(*) FROM Students) AS Students,
                       (SELECT COUNT(*) FROM Distributions) AS Distributions
                """).SingleAsync(cancellationToken);

            return new ImportPreview
            {
                Files = parsed.Files,
                Errors = limitErrors(parsed.Errors),
                CurrentSubjects = counts.Subjects,
                CurrentStudents = counts.Students,
                CurrentDistributions = counts.Distributions
            };
        }

        private sealed class DataCounts
        {
            public int Subjects { get; set; }
            public int Students { get; set; }
            public int Distributions { get; set; }
        }

        public async Task AddFromFiles(IList<UploadResult> files, CancellationToken cancellationToken)
        {
            // Parse and validate every file before touching existing data
            var (subjects, students, _, errors) = parseFiles(files);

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

        private sealed record ParsedFiles(List<Subject> Subjects, List<Student> Students, List<ImportFilePreview> Files, List<string> Errors);

        // Shared by preview and import so both apply exactly the same rules
        private static ParsedFiles parseFiles(IList<UploadResult> files)
        {
            ParsedFiles parsed = new(new(), new(), new(), new());
            foreach (var file in files)
                parsed.Files.Add(readFile(file, parsed.Students, parsed.Subjects, parsed.Errors));
            return parsed;
        }

        private static string formatErrors(List<string> errors)
            => "Import failed. No data was changed.\n" + string.Join("\n", limitErrors(errors));

        private static List<string> limitErrors(List<string> errors)
        {
            const int maxShown = 10;
            var shown = errors.Take(maxShown).ToList();
            if (errors.Count > maxShown)
                shown.Add($"...and {errors.Count - maxShown} more.");
            return shown;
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

        private static ImportFilePreview readFile(UploadResult file, List<Student> allStudents, List<Subject> allSubjects, List<string> errors)
        {
            var fileName = $"\"{file.FileName}\"";
            ImportFilePreview preview = new() { FileName = file.FileName };

            using var package = openPackage(file.Path!);
            if (package is null)
            {
                errors.Add($"{fileName}: not a valid Excel (.xlsx) file.");
                return preview;
            }

            var sheets = package.Workbook.Worksheets;
            if (sheets.Count == 0)
            {
                errors.Add($"{fileName}: workbook has no sheets.");
                return preview;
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

            preview.Semesters = subjects.Select(s => s.Semester).Distinct().Order().ToList();
            preview.Subjects = subjects.Count;
            preview.EnglishStudents = students.Count(s => s.Language == "EN");
            preview.FrenchStudents = students.Count(s => s.Language == "FR");
            return preview;
        }

        // Matches what readFile accepts: one "<semester> (EN)" and one "<semester> (FR)" sheet, subject names
        // in row 1 (same column = same subject in both languages), students listed below their subject
        public static byte[] CreateTemplate()
        {
            using var excel = new ExcelPackage();
            addTemplateSheet(excel, "S1 (EN)", new[]
            {
                new[] { "Mathematics", "Ali Haddad", "Sara Khoury" },
                new[] { "Physics", "Ali Haddad" },
            });
            addTemplateSheet(excel, "S1 (FR)", new[]
            {
                new[] { "Mathématiques", "Jean Nassar" },
                new[] { "Physique", "Jean Nassar", "Maya Saad" },
            });
            return excel.GetAsByteArray();
        }

        private static void addTemplateSheet(ExcelPackage excel, string name, string[][] columns)
        {
            var sheet = excel.Workbook.Worksheets.Add(name);
            for (int c = 0; c < columns.Length; c++)
            {
                for (int r = 0; r < columns[c].Length; r++)
                    sheet.Cells[r + 1, c + 1].Value = columns[c][r];
                sheet.Column(c + 1).Width = 22;
            }
            sheet.Row(1).Style.Font.Bold = true;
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