using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Tests;

public class RoomServiceTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private async Task<Room> Add(ushort number, ushort capacity)
    {
        using var context = _db.NewContext();
        return await new RoomService(context).AddRoomAsync(new Room { Number = number, Capacity = capacity }, default);
    }

    private int RoomCount()
    {
        using var context = _db.NewContext();
        return context.Rooms.Count();
    }

    [Fact]
    public async Task Adds_a_valid_room()
    {
        await Add(101, 30);

        Assert.Equal(1, RoomCount());
    }

    [Fact]
    public async Task Rejects_duplicate_room_number()
    {
        await Add(101, 30);

        await Assert.ThrowsAsync<DistributionException>(() => Add(101, 20));

        Assert.Equal(1, RoomCount());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public async Task Rejects_capacity_outside_1_to_999(ushort capacity)
    {
        await Assert.ThrowsAsync<DistributionException>(() => Add(101, capacity));

        Assert.Equal(0, RoomCount());
    }

    [Fact]
    public async Task Rejects_room_number_above_999()
    {
        await Assert.ThrowsAsync<DistributionException>(() => Add(1000, 10));
    }

    [Fact]
    public async Task Update_cannot_take_another_rooms_number()
    {
        await Add(101, 30);
        var second = await Add(102, 30);

        using var context = _db.NewContext();
        var ex = await Assert.ThrowsAsync<DistributionException>(
            () => new RoomService(context).UpdateRoomAsync(new Room { Id = second.Id, Number = 101, Capacity = 30 }, default));

        Assert.Contains("already exists", ex.Message);
    }

    [Fact]
    public async Task Update_can_keep_its_own_number_and_change_capacity()
    {
        var room = await Add(101, 30);

        using (var context = _db.NewContext())
            await new RoomService(context).UpdateRoomAsync(new Room { Id = room.Id, Number = 101, Capacity = 40 }, default);

        using var check = _db.NewContext();
        Assert.Equal(40, check.Rooms.Single().Capacity);
    }

    [Fact]
    public async Task Update_rejects_zero_capacity()
    {
        var room = await Add(101, 30);

        using var context = _db.NewContext();
        await Assert.ThrowsAsync<DistributionException>(
            () => new RoomService(context).UpdateRoomAsync(new Room { Id = room.Id, Number = 101, Capacity = 0 }, default));
    }

    [Fact]
    public async Task Delete_removes_room_and_rejects_unknown_id()
    {
        var room = await Add(101, 30);

        using (var context = _db.NewContext())
            Assert.Equal(101, await new RoomService(context).DeleteAsync(room.Id, default));
        Assert.Equal(0, RoomCount());

        using var context2 = _db.NewContext();
        await Assert.ThrowsAsync<DistributionException>(() => new RoomService(context2).DeleteAsync(room.Id, default));
    }

    [Fact]
    public async Task Capacity_summary_is_empty_without_rooms_or_subjects()
    {
        using var context = _db.NewContext();
        var summary = await new RoomService(context).GetCapacitySummaryAsync(default);

        Assert.Equal(0, summary.RoomCount);
        Assert.Equal(0, summary.TotalSeats);
        Assert.Null(summary.LargestSubjectEnglishName);
        Assert.Null(summary.LargestSubjectFrenchName);
        Assert.Equal(0, summary.LargestSubjectStudents);
    }

    [Fact]
    public async Task Capacity_summary_totals_seats_and_finds_largest_subject()
    {
        _db.AddRooms((101, 30), (102, 999), (103, 5));
        _db.AddSubject("Physics", TestDb.Students("E", 3, "p"));
        _db.AddSubject("Calculus", TestDb.Students("F", 20, "c"));
        _db.AddSubject("Empty", []);

        using var context = _db.NewContext();
        var summary = await new RoomService(context).GetCapacitySummaryAsync(default);

        Assert.Equal(3, summary.RoomCount);
        Assert.Equal(1034, summary.TotalSeats);
        Assert.Equal("Calculus", summary.LargestSubjectEnglishName);
        Assert.Equal("Calculus FR", summary.LargestSubjectFrenchName);
        Assert.Equal(20, summary.LargestSubjectStudents);
    }

    [Fact]
    public async Task Capacity_summary_counts_students_shared_between_subjects()
    {
        var shared = TestDb.Students("E", 4, "s");
        _db.AddSubject("Algebra", shared);
        using (var context = _db.NewContext())
        {
            var students = context.Students.ToList();
            context.Subjects.Add(new Subject { Address = "A", Semester = "S1", EnglishName = "Biology", FrenchName = "Bio", Students = students.Take(2).ToList() });
            context.SaveChanges();
        }

        using var check = _db.NewContext();
        var summary = await new RoomService(check).GetCapacitySummaryAsync(default);

        Assert.Equal(0, summary.RoomCount);
        Assert.Equal("Algebra", summary.LargestSubjectEnglishName);
        Assert.Equal(4, summary.LargestSubjectStudents);
    }

    private async Task<RoomRangeResult> AddRange(int from, int to, int capacity)
    {
        using var context = _db.NewContext();
        return await new RoomService(context).AddRoomsAsync(new RoomRangeRequest { From = from, To = to, Capacity = capacity }, default);
    }

    [Fact]
    public async Task Range_adds_every_room_with_the_capacity()
    {
        var result = await AddRange(201, 210, 30);

        Assert.Equal(Enumerable.Range(201, 10), result.Added.Select(r => (int)r.Number));
        Assert.All(result.Added, r => Assert.True(r.Id > 0));
        Assert.Empty(result.Skipped);
        using var check = _db.NewContext();
        Assert.Equal(10, check.Rooms.Count(r => r.Capacity == 30));
    }

    [Fact]
    public async Task Range_with_equal_bounds_adds_one_room()
    {
        var result = await AddRange(5, 5, 12);

        Assert.Equal(5, Assert.Single(result.Added).Number);
        Assert.Equal(1, RoomCount());
    }

    [Fact]
    public async Task Range_skips_existing_numbers_and_keeps_their_capacity()
    {
        _db.AddRooms((202, 20), (204, 15), (300, 40));

        var result = await AddRange(201, 205, 30);

        Assert.Equal(new ushort[] { 201, 203, 205 }, result.Added.Select(r => r.Number));
        Assert.Equal(new ushort[] { 202, 204 }, result.Skipped);
        using var check = _db.NewContext();
        Assert.Equal(20, check.Rooms.Single(r => r.Number == 202).Capacity);
        Assert.Equal(6, check.Rooms.Count());
    }

    [Fact]
    public async Task Range_fails_when_every_number_exists()
    {
        _db.AddRooms((201, 20), (202, 20));

        var ex = await Assert.ThrowsAsync<DistributionException>(() => AddRange(201, 202, 30));
        Assert.Equal("Rooms 201 to 202 already exist", ex.Message);

        var single = await Assert.ThrowsAsync<DistributionException>(() => AddRange(201, 201, 30));
        Assert.Equal("Room 201 already exists", single.Message);
        Assert.Equal(2, RoomCount());
    }

    [Theory]
    [InlineData(0, 5, 30)]
    [InlineData(1, 1000, 30)]
    [InlineData(10, 9, 30)]
    [InlineData(1, 101, 30)]
    [InlineData(1, 5, 0)]
    [InlineData(1, 5, 1000)]
    [InlineData(-1, 5, 30)]
    public async Task Range_rejects_invalid_requests(int from, int to, int capacity)
    {
        await Assert.ThrowsAsync<DistributionException>(() => AddRange(from, to, capacity));

        Assert.Equal(0, RoomCount());
    }

    [Fact]
    public async Task Range_accepts_the_maximum_size()
    {
        var result = await AddRange(900, 999, 1);

        Assert.Equal(RoomRangeRequest.MaxRooms, result.Added.Count);
    }

    [Fact]
    public async Task Usage_counts_subjects_and_students_seated_in_the_room()
    {
        _db.AddRooms((101, 3), (102, 30));
        _db.AddSubject("Physics", TestDb.Students("E", 5, "p"));
        _db.AddSubject("Calculus", TestDb.Students("F", 2, "c"));
        _db.AddSubject("Empty", []);
        using (var context = _db.NewContext())
            await new DistributionService(context).DistributeAllAsync(default);

        using var check = _db.NewContext();
        var rooms = check.Rooms.OrderBy(r => r.Number).ToList();
        var service = new RoomService(check);

        var first = await service.GetUsageAsync(rooms[0].Id, default);
        Assert.Equal(2, first.SubjectIds.Count);
        Assert.Equal(5, first.StudentCount);

        // Physics overflows into the second room: 3 in 101, 2 in 102
        var second = await service.GetUsageAsync(rooms[1].Id, default);
        Assert.Equal(check.Subjects.Single(s => s.EnglishName == "Physics").Id, Assert.Single(second.SubjectIds));
        Assert.Equal(2, second.StudentCount);
    }

    [Fact]
    public async Task Usage_is_empty_for_an_unused_room_and_rejects_unknown_id()
    {
        var room = await Add(101, 30);

        using var context = _db.NewContext();
        var usage = await new RoomService(context).GetUsageAsync(room.Id, default);
        Assert.Empty(usage.SubjectIds);
        Assert.Equal(0, usage.StudentCount);

        await Assert.ThrowsAsync<DistributionException>(() => new RoomService(context).GetUsageAsync(999, default));
    }

    [Fact]
    public async Task GetById_rejects_unknown_id()
    {
        using var context = _db.NewContext();
        var ex = await Assert.ThrowsAsync<DistributionException>(() => new RoomService(context).GetById(999, default));

        Assert.Equal("Room not found", ex.Message);
    }
}
