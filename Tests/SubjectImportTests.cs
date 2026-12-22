using Microsoft.EntityFrameworkCore;

using OfficeOpenXml;

using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Tests;

public class SubjectImportTests : IDisposable
{
    private readonly TestDb _db = new();
    private readonly string _dir = Directory.CreateTempSubdirectory("sd-tests").FullName;

    public void Dispose()
    {
        _db.Dispose();
        Directory.Delete(_dir, true);
    }

    // Each sheet is a list of columns; each column lists cells from row 1 downwards
    private UploadResult Workbook(string fileName, Dictionary<string, string[][]> sheets)
    {
        var path = Path.Combine(_dir, fileName);
        using (var package = new ExcelPackage())
        {
            foreach (var (name, columns) in sheets)
            {
                var sheet = package.Workbook.Worksheets.Add(name);
                for (int c = 0; c < columns.Length; c++)
                    for (int r = 0; r < columns[c].Length; r++)
                        sheet.Cells[r + 1, c + 1].Value = columns[c][r];
            }
            package.SaveAs(new FileInfo(path));
        }
        return new UploadResult { FileName = fileName, Path = path, Uploaded = true };
    }

    private UploadResult ValidWorkbook(string fileName = "good.xlsx") => Workbook(fileName, new()
    {
        ["S1 (EN)"] = new[] { new[] { "Math", "Ali", "Sara" }, new[] { "Physics", "Ali" } },
        ["S1 (FR)"] = new[] { new[] { "Maths", "Jean" }, new[] { "Physique" } },
    });

    private async Task Import(params UploadResult[] files)
    {
        using var context = _db.NewContext();
        await new SubjectService(context).AddFromFiles(files, default);
    }

    private (int subjects, int students) Counts()
    {
        using var context = _db.NewContext();
        return (context.Subjects.Count(), context.Students.Count());
    }

    [Fact]
    public async Task Imports_subjects_students_and_links_them()
    {
        await Import(ValidWorkbook());

        using var context = _db.NewContext();
        var math = context.Subjects.Include(s => s.Students).Single(s => s.EnglishName == "Math");
        var physics = context.Subjects.Include(s => s.Students).Single(s => s.EnglishName == "Physics");
        Assert.Equal("Maths", math.FrenchName);
        Assert.Equal("Physique", physics.FrenchName);
        Assert.Equal(new[] { "Ali", "Jean", "Sara" }, math.Students.Select(s => s.Name).Order());
        Assert.Equal(new[] { "Ali" }, physics.Students.Select(s => s.Name));
        // A student listed under two subjects is one row; language comes from the sheet
        Assert.Equal(3, context.Students.Count());
        Assert.Equal("EN", context.Students.Single(s => s.Name == "Ali").Language);
        Assert.Equal("FR", context.Students.Single(s => s.Name == "Jean").Language);
    }

    [Fact]
    public async Task Replaces_existing_data_including_distributions()
    {
        var old = _db.AddSubject("Old", TestDb.Students("EN", 2, "old"));
        _db.AddRooms((1, 5));
        using (var context = _db.NewContext())
        {
            var subject = context.Subjects.Include(s => s.Students).Single();
            context.Distributions.Add(new(subject, context.Rooms.Single(), subject.Students));
            context.SaveChanges();
        }

        await Import(ValidWorkbook());

        using var check = _db.NewContext();
        Assert.DoesNotContain(check.Subjects, s => s.EnglishName == "Old");
        Assert.Equal(2, check.Subjects.Count());
        Assert.Empty(check.Distributions);
        Assert.Equal(1, check.Rooms.Count()); // rooms are not part of the import
    }

    [Fact]
    public async Task Distinguishes_columns_beyond_Z()
    {
        var en = Enumerable.Range(0, 27).Select(i => new[] { $"Subject{i}", $"student{i}" }).ToArray();
        var fr = Enumerable.Range(0, 27).Select(i => new[] { $"Sujet{i}" }).ToArray();

        await Import(Workbook("wide.xlsx", new() { ["S1 (EN)"] = en, ["S1 (FR)"] = fr }));

        Assert.Equal((27, 27), Counts()); // column AA must not collapse into column A
    }

    [Fact]
    public async Task Same_student_listed_twice_under_one_subject_is_counted_once()
    {
        await Import(Workbook("dup.xlsx", new()
        {
            ["S1 (EN)"] = new[] { new[] { "Math", "Ali", "Ali" } },
            ["S1 (FR)"] = new[] { new[] { "Maths" } },
        }));

        using var context = _db.NewContext();
        Assert.Single(context.Subjects.Include(s => s.Students).Single().Students);
    }

    // Every case below must fail with a useful message and leave existing data alone
    public static IEnumerable<object[]> BadWorkbooks => new[]
    {
        new object[] { "not an xlsx file", "not a valid Excel", null! },
        new object[] { "wrong sheet name", "sheet name must look like", new Dictionary<string, string[][]>
            { ["Sheet1"] = new[] { new[] { "Math", "Ali" } } } },
        new object[] { "unknown language", "sheet name must look like", new Dictionary<string, string[][]>
            { ["S1 (DE)"] = new[] { new[] { "Math", "Ali" } } } },
        new object[] { "missing French name", "has no French name", new Dictionary<string, string[][]>
            { ["S1 (EN)"] = new[] { new[] { "Math", "Ali" } } } },
        new object[] { "missing English name", "has no English name", new Dictionary<string, string[][]>
            { ["S1 (FR)"] = new[] { new[] { "Maths", "Jean" } } } },
        new object[] { "student in column without subject", "cell B2", new Dictionary<string, string[][]>
            {
                ["S1 (EN)"] = new[] { new[] { "Math", "Ali" }, new[] { null!, "Orphan" } },
                ["S1 (FR)"] = new[] { new[] { "Maths" } },
            } },
        new object[] { "no students", "no students found", new Dictionary<string, string[][]>
            {
                ["S1 (EN)"] = new[] { new[] { "Math" } },
                ["S1 (FR)"] = new[] { new[] { "Maths" } },
            } },
    };

    private UploadResult BadFile(Dictionary<string, string[][]>? sheets)
    {
        if (sheets is not null)
            return Workbook("bad.xlsx", sheets);
        var path = Path.Combine(_dir, "garbage.xlsx");
        File.WriteAllText(path, "this is not an excel file");
        return new UploadResult { FileName = "garbage.xlsx", Path = path };
    }

    [Theory]
    [MemberData(nameof(BadWorkbooks))]
    public async Task Bad_file_is_rejected_with_message_and_data_is_kept(string description, string expectedMessage, Dictionary<string, string[][]>? sheets)
    {
        _db.AddSubject("Existing", TestDb.Students("EN", 2, "keep"));
        var file = BadFile(sheets);

        var ex = await Assert.ThrowsAsync<DistributionException>(() => Import(file));

        Assert.True(ex.Message.Contains(expectedMessage), $"[{description}] message was: {ex.Message}");
        Assert.Contains("No data was changed", ex.Message);
        using var context = _db.NewContext();
        Assert.Equal("Existing", context.Subjects.Single().EnglishName);
        Assert.Equal(2, context.Students.Count());
    }

    [Fact]
    public async Task One_bad_file_rejects_the_whole_batch_and_names_the_bad_file()
    {
        var good = ValidWorkbook("good.xlsx");
        var bad = Workbook("bad.xlsx", new() { ["Sheet1"] = new[] { new[] { "Math", "Ali" } } });

        var ex = await Assert.ThrowsAsync<DistributionException>(() => Import(good, bad));

        Assert.Contains("\"bad.xlsx\"", ex.Message);
        Assert.DoesNotContain("good.xlsx", ex.Message);
        Assert.Equal((0, 0), Counts()); // nothing from the good file was saved either
    }

    [Fact]
    public async Task Reports_every_problem_not_just_the_first()
    {
        var bad = Workbook("bad.xlsx", new()
        {
            ["Sheet1"] = new[] { new[] { "Math", "Ali" } },
            ["S2 (EN)"] = new[] { new[] { "Physics", "Ali" } },
        });

        var ex = await Assert.ThrowsAsync<DistributionException>(() => Import(bad));

        Assert.Contains("sheet \"Sheet1\"", ex.Message);
        Assert.Contains("no French name", ex.Message);
    }

    private async Task<ImportPreview> Preview(params UploadResult[] files)
    {
        using var context = _db.NewContext();
        return await new SubjectService(context).PreviewFiles(files, default);
    }

    [Fact]
    public async Task Preview_summarizes_files_and_current_data_without_changing_anything()
    {
        _db.AddSubject("Existing", TestDb.Students("EN", 2, "keep"));
        _db.AddRooms((1, 5));
        using (var context = _db.NewContext())
        {
            var subject = context.Subjects.Include(s => s.Students).Single();
            context.Distributions.Add(new(subject, context.Rooms.Single(), subject.Students));
            context.SaveChanges();
        }

        var preview = await Preview(ValidWorkbook("a.xlsx"), ValidWorkbook("b.xlsx"));

        Assert.Empty(preview.Errors);
        Assert.Equal((1, 2, 1), (preview.CurrentSubjects, preview.CurrentStudents, preview.CurrentDistributions));
        var file = preview.Files[0];
        Assert.Equal("a.xlsx", file.FileName);
        Assert.Equal(new[] { "S1" }, file.Semesters);
        Assert.Equal((2, 2, 1), (file.Subjects, file.EnglishStudents, file.FrenchStudents));
        Assert.Equal((4, 6), (preview.NewSubjects, preview.NewStudents));
        Assert.Equal((1, 2), Counts());
    }

    [Theory]
    [MemberData(nameof(BadWorkbooks))]
    public async Task Preview_reports_the_same_problems_import_rejects(string description, string expectedMessage, Dictionary<string, string[][]>? sheets)
    {
        _db.AddSubject("Existing", TestDb.Students("EN", 2, "keep"));

        var preview = await Preview(BadFile(sheets));

        Assert.True(preview.Errors.Any(e => e.Contains(expectedMessage)), $"[{description}] errors were: {string.Join(" | ", preview.Errors)}");
        Assert.Equal((1, 2), Counts());
    }

    [Fact]
    public async Task Template_imports_successfully()
    {
        var path = Path.Combine(_dir, "template.xlsx");
        File.WriteAllBytes(path, SubjectService.CreateTemplate());
        var template = new UploadResult { FileName = "template.xlsx", Path = path, Uploaded = true };

        Assert.Empty((await Preview(template)).Errors);
        await Import(template);

        using var context = _db.NewContext();
        var subjects = context.Subjects.Include(s => s.Students).OrderBy(s => s.Address).ToList();
        Assert.Equal(new[] { "Mathematics", "Physics" }, subjects.Select(s => s.EnglishName));
        Assert.Equal(new[] { "Mathématiques", "Physique" }, subjects.Select(s => s.FrenchName));
        Assert.All(subjects, s => Assert.Equal(3, s.Students.Count));
    }
}
