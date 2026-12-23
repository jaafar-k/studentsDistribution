using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Tests;

public class PrintoutTests : IDisposable
{
    private readonly TestDb _db = new();

    public void Dispose() => _db.Dispose();

    private Task<DateTime?> SetExam(int subjectId, DateTime? start)
    {
        using var context = _db.NewContext();
        return new SubjectService(context).SetExamStartAsync(subjectId, start, default);
    }

    [Fact]
    public async Task Exam_start_is_saved_to_the_minute_and_shown_on_the_charts()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 2, "e"));
        _db.AddRooms((1, 5));
        using (var context = _db.NewContext())
            await new DistributionService(context).DistrubuteAsync(subject.Id, default);

        var saved = await SetExam(subject.Id, new DateTime(2027, 1, 15, 9, 30, 45, DateTimeKind.Utc));

        var expected = new DateTime(2027, 1, 15, 9, 30, 0);
        Assert.Equal(expected, saved);
        Assert.Equal(DateTimeKind.Unspecified, saved!.Value.Kind);
        using var read = _db.NewContext();
        Assert.Equal(expected, read.Subjects.Single(s => s.Id == subject.Id).ExamStart);
        var charts = await new DistributionService(read).GetChartsBySubjectIdAsync(subject.Id, default);
        Assert.Equal(expected, charts.Single().Subject.ExamStart);
    }

    [Fact]
    public async Task Exam_start_can_be_cleared()
    {
        var subject = _db.AddSubject("Math", TestDb.Students("EN", 1, "e"));
        await SetExam(subject.Id, new DateTime(2027, 1, 15, 9, 0, 0));

        Assert.Null(await SetExam(subject.Id, null));

        using var read = _db.NewContext();
        Assert.Null(read.Subjects.Single().ExamStart);
    }

    [Fact]
    public async Task Exam_start_of_unknown_subject_is_rejected()
    {
        var ex = await Assert.ThrowsAsync<DistributionException>(() => SetExam(999, DateTime.Today));
        Assert.Equal("Subject not found", ex.Message);
    }

    private static StudentViewModel Student(int id, string name, string language = "en")
        => new() { Id = id, Name = name, Language = language };

    private static DistributionViewModel Room(int number, List<int?>? seats, params StudentViewModel[] students)
        => new() { Room = new RoomViewModel { Number = (ushort)number }, Students = students.ToList(), Seats = seats };

    [Fact]
    public void Sheet_lists_every_room_by_name_with_default_seats()
    {
        var sheet = ExamSheet.Alphabetical(new[]
        {
            // Out of id order on purpose: the default layout seats students by id
            Room(2, null, Student(3, "carla"), Student(1, "Bilal", "fr")),
            Room(1, null, Student(2, "Adam"), Student(4, "Ziad")),
        });

        Assert.Equal(["Adam", "Bilal", "carla", "Ziad"], sheet.Select(s => s.Name));
        Assert.Equal([1, 2, 2, 1], sheet.Select(s => s.Room));
        // Seat index 0 and 2 (each student followed by an empty seat) in a 5-column grid
        Assert.Equal([(1, 1), (1, 1), (1, 3), (1, 3)], sheet.Select(s => (s.Row, s.Seat)));
        Assert.Equal("FR", sheet[1].Language);
    }

    [Fact]
    public void Sheet_uses_the_saved_layout_and_ignores_a_stale_one()
    {
        var saved = Room(1, [null, null, null, null, null, null, 2, null, 1], Student(1, "Adam"), Student(2, "Bilal"));
        var stale = Room(2, [7, 1], Student(1, "Adam"), Student(2, "Bilal"));

        Assert.Equal([(2, 4), (2, 2)], ExamSheet.Alphabetical(saved).Select(s => (s.Row, s.Seat)));
        Assert.Equal([(1, 1), (1, 3)], ExamSheet.Alphabetical(stale).Select(s => (s.Row, s.Seat)));
    }

    [Fact]
    public async Task Sheet_seats_match_the_students_page()
    {
        var subject = _db.AddSubject("Math", [.. TestDb.Students("EN", 4, "e"), .. TestDb.Students("FR", 3, "f")]);
        _db.AddRooms((1, 4), (2, 4));
        List<int> ids;
        using (var context = _db.NewContext())
            ids = (await new DistributionService(context).DistrubuteAsync(subject.Id, default)).Select(d => d.Id).ToList();
        using (var context = _db.NewContext())
        {
            var students = context.Distributions.Where(d => d.Id == ids[0]).SelectMany(d => d.Students)
                .Select(s => s.Id).OrderByDescending(id => id).ToList();
            await new DistributionService(context).SaveSeatsAsync(ids[0], [null, .. students.Cast<int?>()], default);
        }

        using var read = _db.NewContext();
        var sheet = ExamSheet.Alphabetical(await new DistributionService(read).GetChartsBySubjectIdAsync(subject.Id, default));
        var page = (await new StudentService(read).GetWithRoomsAsync(default))
            .ToDictionary(s => s.Id, s => s.Subjects.Single());

        Assert.Equal(7, sheet.Count);
        Assert.All(sheet, s =>
        {
            var expected = page[s.Id];
            Assert.Equal((expected.Room, expected.SeatRow, expected.SeatColumn), ((int?)s.Room, (int?)s.Row, (int?)s.Seat));
        });
    }
}
