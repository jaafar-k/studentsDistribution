namespace StudentsDistribution.Shared
{
    /// <summary>
    /// Seat arrangement of a room, shared by the seating chart, the Students page and the printouts.
    /// Seats are numbered row by row: index i is row i / Columns + 1, seat i % Columns + 1.
    /// </summary>
    public static class SeatLayout
    {
        public const int Columns = 5;

        public static int Row(int index) => index / Columns + 1;
        public static int Seat(int index) => index % Columns + 1;

        // Each student, in the given order, followed by an empty seat
        public static List<int?> Default(IEnumerable<int> studentIds)
            => studentIds.SelectMany(id => new int?[] { id, null }).ToList();

        // The saved layout when it seats exactly these students once each, otherwise the default one
        public static List<int?> Resolve(IReadOnlyCollection<int> studentIds, List<int?>? saved)
        {
            var seated = saved?.Where(id => id.HasValue).Select(id => id!.Value).ToList();
            if (saved is not null && seated!.Count == studentIds.Count && seated.ToHashSet().SetEquals(studentIds))
                return saved;
            return Default(studentIds);
        }
    }
}
