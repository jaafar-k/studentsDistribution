using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Tests;

public class SeatingTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    // Distributes a 3-student subject into one room; returns (distribution id, student ids)
    private async Task<(int id, List<int> students)> Distributed()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 3, "e"));
        _db.AddRooms((1, 5));
        using var context = _db.NewContext();
        var distribution = (await new DistributionService(context).DistrubuteAsync(subject.Id, default)).Single();
        return (distribution.Id, distribution.Students.Select(s => s.Id).ToList());
    }

    private Task<List<int?>> Save(int id, List<int?>? seats)
    {
        using var context = _db.NewContext();
        return new DistributionService(context).SaveSeatsAsync(id, seats, default);
    }

    [Fact]
    public async Task New_distribution_has_default_layout()
    {
        var (id, _) = await Distributed();

        using var context = _db.NewContext();
        Assert.Null((await new DistributionService(context).GetByIdAsync(id, default)).Seats);
    }

    [Fact]
    public async Task Valid_layout_is_saved_and_returned()
    {
        var (id, s) = await Distributed();
        List<int?> seats = [s[2], null, s[0], null, null, s[1]];

        await Save(id, seats);

        using var context = _db.NewContext();
        var distribution = await new DistributionService(context).GetByIdAsync(id, default);
        Assert.Equal(seats, distribution.Seats);
    }

    [Fact]
    public async Task Layout_can_be_saved_again()
    {
        var (id, s) = await Distributed();
        await Save(id, [s[0], null, s[1], null, s[2], null]);

        await Save(id, [s[1], s[0], s[2]]);

        using var context = _db.NewContext();
        Assert.Equal([s[1], s[0], s[2]], context.Distributions.Single(d => d.Id == id).Seats);
    }

    public static TheoryData<string> InvalidLayouts => new() { "missing", "duplicate", "foreign", "too long", "null" };

    [Theory]
    [MemberData(nameof(InvalidLayouts))]
    public async Task Invalid_layout_is_rejected_and_not_saved(string kind)
    {
        var (id, s) = await Distributed();
        int foreign = s.Max() + 100;
        List<int?>? seats = kind switch
        {
            "missing" => [s[0], null, s[1], null],
            "duplicate" => [s[0], null, s[1], null, s[1], null],
            "foreign" => [s[0], null, s[1], null, foreign, null],
            "too long" => [s[0], null, s[1], null, s[2], null, null],
            _ => null
        };

        var ex = await Assert.ThrowsAsync<DistributionException>(() => Save(id, seats));

        Assert.Equal("Invalid seat layout", ex.Message);
        using var context = _db.NewContext();
        Assert.Null(context.Distributions.Single(d => d.Id == id).Seats);
    }

    [Fact]
    public async Task Unknown_distribution_is_rejected()
    {
        var ex = await Assert.ThrowsAsync<DistributionException>(() => Save(999, [null]));
        Assert.Equal("Distribution not found", ex.Message);

        using var context = _db.NewContext();
        ex = await Assert.ThrowsAsync<DistributionException>(
            () => new DistributionService(context).GetByIdAsync(999, default));
        Assert.Equal("Distribution not found", ex.Message);

        ex = await Assert.ThrowsAsync<DistributionException>(
            () => new DistributionService(context).ResetSeatsAsync(999, default));
        Assert.Equal("Distribution not found", ex.Message);
    }

    [Fact]
    public async Task Reset_clears_saved_layout()
    {
        var (id, s) = await Distributed();
        await Save(id, [s[2], null, s[0], null, null, s[1]]);

        using (var context = _db.NewContext())
            await new DistributionService(context).ResetSeatsAsync(id, default);

        using var check = _db.NewContext();
        Assert.Null(check.Distributions.Single(d => d.Id == id).Seats);
    }

    [Fact]
    public async Task Distribution_lists_sibling_rooms_of_its_subject()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 4, "e"));
        _db.AddRooms((1, 2), (2, 2));
        using (var context = _db.NewContext())
            await new DistributionService(context).DistrubuteAsync(subject.Id, default);

        using var read = _db.NewContext();
        var id = read.Distributions.Min(d => d.Id);
        var distribution = await new DistributionService(read).GetByIdAsync(id, default);

        Assert.Equal(2, distribution.Subject.Distributions.Count);
        Assert.Equal(distribution.Students.Select(x => x.Id).Order(), distribution.Students.Select(x => x.Id));
    }

    [Fact]
    public async Task Subject_charts_include_every_room_with_students_and_seats()
    {
        var subject = _db.AddSubject("Math", [.. TestDb.Students("EN", 3, "e"), .. TestDb.Students("FR", 2, "f")]);
        var other = _db.AddSubject("Physics", TestDb.Students("EN", 1, "p"));
        _db.AddRooms((2, 3), (1, 3));
        List<int> ids;
        using (var context = _db.NewContext())
        {
            var service = new DistributionService(context);
            ids = (await service.DistrubuteAsync(subject.Id, default)).Select(d => d.Id).ToList();
            await service.DistrubuteAsync(other.Id, default);
        }
        using (var context = _db.NewContext())
        {
            var students = context.Distributions.Where(d => d.Id == ids[1]).SelectMany(d => d.Students)
                .Select(x => x.Id).ToList();
            await new DistributionService(context).SaveSeatsAsync(ids[1], [null, .. students.Cast<int?>()], default);
        }

        using var read = _db.NewContext();
        var charts = await new DistributionService(read).GetChartsBySubjectIdAsync(subject.Id, default);

        Assert.Equal([1, 2], charts.Select(c => (int)c.Room.Number));
        Assert.All(charts, c => Assert.Equal("Math", c.Subject.EnglishName));
        Assert.Equal(5, charts.Sum(c => c.Students.Count));
        Assert.Equal(["EN", "EN", "EN"], charts[0].Students.Select(x => x.Language));
        Assert.Null(charts[0].Seats);
        Assert.Null(charts[1].Seats![0]);
        Assert.Equal(3, charts[1].Seats!.Count);
    }

    [Fact]
    public async Task Subject_without_distributions_has_no_charts()
    {
        using var context = _db.NewContext();
        Assert.Empty(await new DistributionService(context).GetChartsBySubjectIdAsync(42, default));
    }
}
