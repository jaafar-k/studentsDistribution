using Microsoft.EntityFrameworkCore;

using OfficeOpenXml;

using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Tests;

public class SubjectExportTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private async Task<ExcelWorksheet> Export()
    {
        using var context = _db.NewContext();
        var bytes = await new SubjectService(context).ExportToExcelAsync(default);
        // Workbook outlives this method, so it is not disposed here
        return new ExcelPackage(new MemoryStream(bytes)).Workbook.Worksheets["Distribution"];
    }

    private async Task DistributeAll()
    {
        using var context = _db.NewContext();
        var service = new DistributionService(context);
        foreach (var id in context.Subjects.Select(s => s.Id).ToList())
            await service.DistrubuteAsync(id, default);
    }

    [Fact]
    public async Task Exports_a_valid_workbook_even_when_empty()
    {
        var sheet = await Export();

        Assert.NotNull(sheet);
    }

    [Fact]
    public async Task Writes_room_headers_and_student_counts_per_semester()
    {
        _db.AddSubject("Math", TestDb.Students("EN", 4, "m"), "S1");
        _db.AddSubject("Physics", TestDb.Students("EN", 2, "p"), "S2");
        _db.AddRooms((101, 10));
        await DistributeAll();

        var sheet = await Export();

        Assert.Equal("S1", sheet.Cells[1, 1].Text);
        Assert.Equal("Subject", sheet.Cells[2, 1].Text);
        Assert.Equal("Room 101", sheet.Cells[2, 2].Text);
        Assert.Equal("Math", sheet.Cells[3, 1].Text);
        Assert.Equal(4, Convert.ToInt32(sheet.Cells[3, 2].Value));
        // Second semester starts below the first; its room headers start in column B again
        Assert.Equal("S2", sheet.Cells[5, 1].Text);
        Assert.Equal("Room 101", sheet.Cells[6, 2].Text);
        Assert.Equal("Physics", sheet.Cells[7, 1].Text);
        Assert.Equal(2, Convert.ToInt32(sheet.Cells[7, 2].Value));
    }
}
