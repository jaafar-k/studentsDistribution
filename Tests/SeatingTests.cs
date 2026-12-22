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
    }
}
