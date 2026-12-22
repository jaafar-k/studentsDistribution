using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;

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
    public async Task GetById_rejects_unknown_id()
    {
        using var context = _db.NewContext();
        var ex = await Assert.ThrowsAsync<DistributionException>(() => new RoomService(context).GetById(999, default));

        Assert.Equal("Room not found", ex.Message);
    }
}
