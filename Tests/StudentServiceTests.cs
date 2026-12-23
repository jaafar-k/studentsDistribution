using Microsoft.EntityFrameworkCore;

using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Tests;

public class StudentServiceTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private async Task Distribute(int subjectId)
    {
        using var context = _db.NewContext();
        await new DistributionService(context).DistrubuteAsync(subjectId, default);
    }

    private async Task<List<StudentsDistribution.Shared.StudentRoomsViewModel>> Load()
    {
        using var context = _db.NewContext();
        return await new StudentService(context).GetWithRoomsAsync(default);
    }

    [Fact]
    public async Task Returns_room_and_default_seat_per_subject()
    {
        var math = _db.AddSubject("Math", TestDb.Students("EN", 4, "s"));
        // Physics shares the Math students so each student has two subjects
        using (var context = _db.NewContext())
        {
            var students = await context.Students.ToListAsync();
            context.Subjects.Add(new Subject { Address = "A", Semester = "S1", EnglishName = "Physics", FrenchName = "Physique", Students = students });
            await context.SaveChangesAsync();
        }
        _db.AddRooms((101, 3), (102, 3));
        await Distribute(math.Id);

        var result = await Load();

        Assert.Equal(["s1", "s2", "s3", "s4"], result.Select(s => s.Name));
        var s3 = result[2].Subjects;
        Assert.Equal(["Math", "Physics"], s3.Select(s => s.SubjectEnglishName));
        Assert.Equal(["Math FR", "Physique"], s3.Select(s => s.SubjectFrenchName));
        // Third student of room 101: seat index 4 in the default layout -> row 1, column 5
        Assert.Equal(101, s3[0].Room);
        Assert.Equal((1, 5), (s3[0].SeatRow, s3[0].SeatColumn));
        Assert.NotNull(s3[0].DistributionId);
        Assert.Null(s3[1].Room);
        Assert.Null(s3[1].DistributionId);

        var s4 = result[3].Subjects[0];
        Assert.Equal(102, s4.Room);
        Assert.Equal((1, 1), (s4.SeatRow, s4.SeatColumn));
    }

    [Fact]
    public async Task Uses_saved_seat_layout()
    {
        var math = _db.AddSubject("Math", TestDb.Students("EN", 3, "s"));
        _db.AddRooms((101, 5));
        await Distribute(math.Id);
        using (var context = _db.NewContext())
        {
            var distribution = await context.Distributions.Include(d => d.Students).SingleAsync();
            var ids = distribution.Students.Select(s => s.Id).OrderBy(id => id).ToList();
            await new DistributionService(context).SaveSeatsAsync(distribution.Id,
                [ids[1], null, null, null, ids[0], ids[2]], default);
        }

        var result = await Load();

        Assert.Equal([(1, 5), (1, 1), (2, 1)],
            result.Select(s => (s.Subjects[0].SeatRow!.Value, s.Subjects[0].SeatColumn!.Value)));
    }

    [Fact]
    public async Task Student_without_distribution_or_subjects_is_listed()
    {
        _db.AddSubject("Math", TestDb.Students("FR", 1, "a"));
        using (var context = _db.NewContext())
        {
            context.Students.Add(new Student("b", "EN"));
            await context.SaveChangesAsync();
        }

        var result = await Load();

        Assert.Equal(2, result.Count);
        var a = Assert.Single(result[0].Subjects);
        Assert.Equal("Math", a.SubjectEnglishName);
        Assert.Null(a.Room);
        Assert.Null(a.SeatRow);
        Assert.Empty(result[1].Subjects);
    }
}
