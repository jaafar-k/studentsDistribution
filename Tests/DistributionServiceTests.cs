using Microsoft.EntityFrameworkCore;

using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Services;

namespace StudentsDistribution.Tests;

public class DistributionServiceTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private Task<List<Server.Models.Distribution>> Distribute(int subjectId)
    {
        using var context = _db.NewContext();
        return new DistributionService(context).DistrubuteAsync(subjectId, default);
    }

    // Per room number: (EN count, FR count), read back from the database
    private Dictionary<ushort, (int en, int fr)> Saved(int subjectId)
    {
        using var context = _db.NewContext();
        return context.Distributions
            .Where(d => d.Subject.Id == subjectId)
            .Include(d => d.Room).Include(d => d.Students)
            .AsEnumerable()
            .ToDictionary(
                d => d.Room.Number,
                d => (d.Students.Count(s => s.Language == "EN"), d.Students.Count(s => s.Language == "FR")));
    }

    [Fact]
    public async Task Fills_rooms_in_number_order_grouped_by_language()
    {
        var subject = _db.AddSubject("Math",
            TestDb.Students("FR", 3, "f").Concat(TestDb.Students("EN", 3, "e")));
        // Inserted out of order on purpose: room 1 must still be filled first
        _db.AddRooms((2, 4), (1, 4));

        await Distribute(subject.Id);

        var saved = Saved(subject.Id);
        Assert.Equal((3, 1), saved[1]); // all English first, then French fill the rest
        Assert.Equal((0, 2), saved[2]);
    }

    [Fact]
    public async Task Never_exceeds_room_capacity_and_places_every_student_once()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 23, "e"));
        _db.AddRooms((1, 10), (2, 10), (3, 10));

        await Distribute(subject.Id);

        using var context = _db.NewContext();
        var distributions = context.Distributions.Include(d => d.Room).Include(d => d.Students).ToList();
        Assert.All(distributions, d => Assert.True(d.Students.Count <= d.Room.Capacity));
        var placed = distributions.SelectMany(d => d.Students).Select(s => s.Id).ToList();
        Assert.Equal(23, placed.Count);
        Assert.Equal(23, placed.Distinct().Count());
    }

    [Fact]
    public async Task Rooms_that_receive_no_students_get_no_distribution()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 3, "e"));
        _db.AddRooms((1, 5), (2, 5), (3, 5));

        var result = await Distribute(subject.Id);

        Assert.Single(result);
        Assert.Single(Saved(subject.Id));
    }

    [Fact]
    public async Task Throws_with_exact_shortage_when_students_exceed_total_capacity()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 12, "e"));
        _db.AddRooms((1, 5), (2, 5));

        var ex = await Assert.ThrowsAsync<NotEnoughCapacityExeption>(() => Distribute(subject.Id));

        Assert.Contains("Add 2 more", ex.Message);
    }

    [Fact]
    public async Task Throws_when_there_are_no_rooms()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 3, "e"));

        await Assert.ThrowsAsync<NoEmptyRoomsExeption>(() => Distribute(subject.Id));
    }

    [Fact]
    public async Task Throws_when_subject_does_not_exist()
    {
        _db.AddRooms((1, 5));

        var ex = await Assert.ThrowsAsync<DistributionException>(() => Distribute(999));

        Assert.Equal("Subject not found", ex.Message);
    }

    [Fact]
    public async Task Redistributing_replaces_previous_distribution()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 6, "e"));
        _db.AddRooms((1, 3), (2, 3));
        await Distribute(subject.Id);

        await Distribute(subject.Id);

        using var context = _db.NewContext();
        Assert.Equal(2, context.Distributions.Count());
    }

    [Fact]
    public async Task Failed_redistribution_keeps_existing_distribution()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 6, "e"));
        _db.AddRooms((1, 3), (2, 3));
        await Distribute(subject.Id);
        using (var context = _db.NewContext())
        {
            context.Rooms.Remove(context.Rooms.First(r => r.Number == 2));
            context.SaveChanges();
        }

        await Assert.ThrowsAsync<NotEnoughCapacityExeption>(() => Distribute(subject.Id));

        // Room 2's row went away with the room, but room 1's distribution must be untouched
        Assert.Equal((3, 0), Saved(subject.Id)[1]);
    }

    [Fact]
    public async Task Different_subjects_can_use_the_same_room()
    {
        var math = _db.AddSubject("Math", TestDb.Students("EN", 3, "m"));
        var physics = _db.AddSubject("Physics", TestDb.Students("EN", 3, "p"));
        _db.AddRooms((1, 5));

        await Distribute(math.Id);
        await Distribute(physics.Id);

        Assert.Single(Saved(math.Id));
        Assert.Single(Saved(physics.Id));
    }

    private Task<int> DistributeAll()
    {
        using var context = _db.NewContext();
        return new DistributionService(context).DistributeAllAsync(default);
    }

    [Fact]
    public async Task DistributeAll_distributes_every_subject_and_replaces_old_rows()
    {
        var math = _db.AddSubject("Math",
            TestDb.Students("FR", 2, "mf").Concat(TestDb.Students("EN", 4, "me")));
        var physics = _db.AddSubject("Physics", TestDb.Students("EN", 3, "p"));
        _db.AddRooms((2, 4), (1, 4));
        await Distribute(math.Id);

        var count = await DistributeAll();

        Assert.Equal(2, count);
        Assert.Equal((4, 0), Saved(math.Id)[1]);
        Assert.Equal((0, 2), Saved(math.Id)[2]);
        Assert.Equal((3, 0), Saved(physics.Id)[1]);
        Assert.Single(Saved(physics.Id));
        using var context = _db.NewContext();
        Assert.Equal(3, context.Distributions.Count());
    }

    [Fact]
    public async Task DistributeAll_capacity_failure_names_subject_and_leaves_database_unchanged()
    {
        var math = _db.AddSubject("Math", TestDb.Students("EN", 4, "m"));
        var physics = _db.AddSubject("Physics", TestDb.Students("EN", 9, "p"));
        _db.AddRooms((1, 4), (2, 4));
        await Distribute(math.Id);

        var ex = await Assert.ThrowsAsync<NotEnoughCapacityExeption>(DistributeAll);

        Assert.Contains("\"Physics\"", ex.Message);
        Assert.Contains("Add 1 more", ex.Message);
        Assert.Equal((4, 0), Saved(math.Id)[1]);
        Assert.Empty(Saved(physics.Id));
    }

    [Fact]
    public async Task DistributeAll_throws_when_there_are_no_rooms()
    {
        _db.AddSubject("Math", TestDb.Students("EN", 3, "e"));

        await Assert.ThrowsAsync<NoEmptyRoomsExeption>(DistributeAll);
    }
}
