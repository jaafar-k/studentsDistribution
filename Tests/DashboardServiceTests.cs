using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Tests;

public class DashboardServiceTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private async Task<DashboardViewModel> Get()
    {
        using var context = _db.NewContext();
        return await new DashboardService(context).GetAsync(default);
    }

    private async Task Distribute(int subjectId)
    {
        using var context = _db.NewContext();
        await new DistributionService(context).DistrubuteAsync(subjectId, default);
    }

    [Fact]
    public async Task Empty_database_has_zero_counts()
    {
        var dashboard = await Get();

        Assert.Equal(0, dashboard.SubjectCount);
        Assert.Equal(0, dashboard.StudentCount);
        Assert.Equal(0, dashboard.RoomCount);
        Assert.Equal(0, dashboard.SeatCount);
        Assert.Empty(dashboard.Subjects);
    }

    [Fact]
    public async Task Counts_subjects_students_by_language_rooms_and_seats()
    {
        _db.AddSubject("Math", TestDb.Students("EN", 3, "e").Concat(TestDb.Students("FR", 2, "f")));
        _db.AddSubject("Physics", TestDb.Students("FR", 1, "p"));
        _db.AddRooms((1, 10), (2, 15));

        var dashboard = await Get();

        Assert.Equal(2, dashboard.SubjectCount);
        Assert.Equal(6, dashboard.StudentCount);
        Assert.Equal(3, dashboard.EnglishStudentCount);
        Assert.Equal(3, dashboard.FrenchStudentCount);
        Assert.Equal(2, dashboard.RoomCount);
        Assert.Equal(25, dashboard.SeatCount);
    }

    [Fact]
    public async Task Flags_subjects_with_students_that_are_not_distributed()
    {
        var distributed = _db.AddSubject("Math", TestDb.Students("EN", 2, "e"));
        var pending = _db.AddSubject("Physics", TestDb.Students("FR", 2, "f"));
        var empty = _db.AddSubject("Chemistry", Array.Empty<Server.Models.Student>());
        _db.AddRooms((1, 10));
        await Distribute(distributed.Id);

        var subjects = (await Get()).Subjects.ToDictionary(s => s.Id);

        Assert.False(subjects[distributed.Id].NeedsDistribution);
        Assert.True(subjects[pending.Id].NeedsDistribution);
        Assert.False(subjects[empty.Id].NeedsDistribution);
    }

    [Fact]
    public async Task Flags_subjects_with_more_students_than_seats()
    {
        var fits = _db.AddSubject("Math", TestDb.Students("EN", 4, "e"));
        var tooBig = _db.AddSubject("Physics", TestDb.Students("FR", 5, "f"));
        _db.AddRooms((1, 2), (2, 2));

        var subjects = (await Get()).Subjects.ToDictionary(s => s.Id);

        Assert.False(subjects[fits.Id].ExceedsSeats);
        Assert.True(subjects[tooBig.Id].ExceedsSeats);
        // Rooms must be added before it can be distributed, so it is only listed once
        Assert.False(subjects[tooBig.Id].NeedsDistribution);
    }

    [Fact]
    public async Task Without_rooms_every_subject_with_students_exceeds_seats()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 1, "e"));

        var dashboard = await Get();

        Assert.True(dashboard.Subjects.Single(s => s.Id == subject.Id).ExceedsSeats);
    }

    [Fact]
    public async Task Lists_distributions_per_room_with_language_counts()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 3, "e").Concat(TestDb.Students("FR", 3, "f")));
        _db.AddRooms((2, 4), (1, 4));
        await Distribute(subject.Id);

        var row = (await Get()).Subjects.Single();

        Assert.Equal(("Math", "Math FR"), (row.EnglishName, row.FrenchName));
        Assert.Equal(6, row.StudentCount);
        Assert.Equal(new ushort[] { 1, 2 }, row.Distributions.Select(d => d.RoomNumber));
        Assert.Equal((3, 1), (row.Distributions[0].EnglishCount, row.Distributions[0].FrenchCount));
        Assert.Equal((0, 2), (row.Distributions[1].EnglishCount, row.Distributions[1].FrenchCount));
    }
}
