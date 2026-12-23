using StudentsDistribution.Shared;

namespace StudentsDistribution.Tests;

public class SeatLayoutTests
{
    private const int Columns = 5;

    private record S(string Name, string? Language);

    // Each student followed by an empty seat, like SeatChart.DefaultSeats
    private static List<S?> Default(IEnumerable<S> students) => students.SelectMany(s => new S?[] { s, null }).ToList();

    private static List<S> Group(string language, int count) =>
        Enumerable.Range(1, count).Select(i => new S($"{language}{i}", language)).ToList();

    private static List<S?> Alternate(IReadOnlyList<S?> seats) => SeatLayout.AlternateLanguages(seats, s => s.Language);

    // Pairs of students sitting next to each other in a row, with only empty seats between them
    private static IEnumerable<(S, S)> RowNeighbours(List<S?> seats)
    {
        for (int row = 0; row * Columns < seats.Count; row++)
        {
            var inRow = seats.Skip(row * Columns).Take(Columns).OfType<S>().ToList();
            for (int i = 1; i < inRow.Count; i++)
                yield return (inRow[i - 1], inRow[i]);
        }
    }

    private static void AssertSameStudentsAndEmpties(List<S?> before, List<S?> after)
    {
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(before.Select(s => s is null), after.Select(s => s is null));
        Assert.Equal(before.OfType<S>().OrderBy(s => s.Name), after.OfType<S>().OrderBy(s => s.Name));
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(6, 5)]
    [InlineData(12, 12)]
    [InlineData(1, 1)]
    public void Balanced_languages_never_sit_side_by_side_or_front_to_back(int en, int fr)
    {
        // Worst case to start from: all English first
        var seats = Default([.. Group("EN", en), .. Group("FR", fr)]);

        var result = Alternate(seats);

        AssertSameStudentsAndEmpties(seats, result);
        Assert.All(RowNeighbours(result), p => Assert.NotEqual(p.Item1.Language, p.Item2.Language));
        for (int i = 0; i + 2 * Columns < result.Count; i++)
            if (result[i] is { } front && result[i + 2 * Columns] is { } back)
                Assert.NotEqual(front.Language, back.Language);
    }

    [Theory]
    [InlineData(10, 3)]
    [InlineData(3, 10)]
    [InlineData(7, 1)]
    [InlineData(20, 9)]
    public void Minority_is_spread_evenly_and_never_adjacent(int en, int fr)
    {
        var seats = Default([.. Group("EN", en), .. Group("FR", fr)]);
        var minority = en < fr ? "EN" : "FR";
        int total = en + fr, count = Math.Min(en, fr);

        var result = Alternate(seats);

        AssertSameStudentsAndEmpties(seats, result);
        var slots = result.OfType<S>().Select((s, i) => (s, i)).Where(x => x.s.Language == minority).Select(x => x.i).ToList();
        Assert.Equal(count, slots.Count);
        // Gaps between minority students differ by at most one
        var gaps = slots.Zip(slots.Skip(1), (a, b) => b - a).ToList();
        if (gaps.Count > 0)
        {
            Assert.All(gaps, g => Assert.True(g >= 2));
            Assert.True(gaps.Max() - gaps.Min() <= 1);
        }
        // Neither end is left with a long run of the majority
        Assert.True(slots[0] <= total / count && total - 1 - slots[^1] <= total / count);
    }

    [Fact]
    public void Single_language_and_empty_rooms_are_unchanged()
    {
        var seats = Default(Group("EN", 4));
        Assert.Equal(seats, Alternate(seats));
        Assert.Equal([null, null], Alternate(new List<S?> { null, null }));
    }

    [Fact]
    public void Custom_empty_seats_are_kept_and_group_order_preserved()
    {
        var en = Group("EN", 3);
        var fr = Group("FR", 3);
        List<S?> seats = [null, en[0], en[1], null, en[2], fr[0], null, null, fr[1], fr[2]];

        var result = Alternate(seats);

        Assert.Equal([null, en[0], fr[0], null, en[1], fr[1], null, null, en[2], fr[2]], result);
    }

    [Fact]
    public void Is_deterministic_and_idempotent()
    {
        var seats = Default([.. Group("FR", 4), .. Group("EN", 7)]);

        var once = Alternate(seats);

        Assert.Equal(once, Alternate(seats));
        Assert.Equal(once, Alternate(once));
    }

    [Fact]
    public void Tie_keeps_the_first_seats_language_and_ignores_case()
    {
        List<S?> seats = [new("a", "fr"), null, new("b", "EN"), null, new("c", "FR"), null, new("d", "en"), null];

        var result = Alternate(seats);

        Assert.Equal(["a", "b", "c", "d"], result.OfType<S>().Select(s => s.Name));
    }

    [Fact]
    public void Other_languages_are_spread_with_the_minority()
    {
        List<S?> seats = Default([.. Group("EN", 4), new S("x", null), .. Group("FR", 1)]);

        var result = Alternate(seats);

        Assert.Equal(["EN1", "x", "EN2", "EN3", "FR1", "EN4"], result.OfType<S>().Select(s => s.Name));
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, 5)]
    [InlineData(9, 4)]
    [InlineData(7, 7)]
    public void Interleave_marks_exact_count_without_neighbours(int total, int count)
    {
        var marked = SeatLayout.Interleave(total, count);

        Assert.Equal(count, marked.Count(m => m));
        if (count * 2 <= total)
            Assert.DoesNotContain(Enumerable.Range(1, total - 1), i => marked[i] && marked[i - 1]);
    }
}
