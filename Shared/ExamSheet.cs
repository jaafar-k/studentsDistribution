namespace StudentsDistribution.Shared
{
    public sealed record SeatedStudent(int Id, string Name, string Language, int Room, int Row, int Seat);

    /// <summary>Student lists for the attendance sheets and the alphabetical door list.</summary>
    public static class ExamSheet
    {
        // Culture-independent so the order doesn't change with the UI language
        public static readonly StringComparer NameComparer = StringComparer.InvariantCultureIgnoreCase;

        // Students of the given rooms with their seats, sorted by name
        public static List<SeatedStudent> Alphabetical(IEnumerable<DistributionViewModel> distributions)
            => distributions.SelectMany(seated)
                .OrderBy(s => s.Name, NameComparer)
                .ThenBy(s => s.Id)
                .ToList();

        public static List<SeatedStudent> Alphabetical(DistributionViewModel distribution)
            => Alphabetical(new[] { distribution });

        private static IEnumerable<SeatedStudent> seated(DistributionViewModel distribution)
        {
            var byId = distribution.Students.ToDictionary(s => s.Id);
            // The default layout lists the room's students by id
            var seats = SeatLayout.Resolve(byId.Keys.Order().ToList(), distribution.Seats);
            for (int i = 0; i < seats.Count; i++)
            {
                if (seats[i] is not int id)
                    continue;
                var student = byId[id];
                yield return new(id, student.Name, student.Language?.ToUpperInvariant() ?? "",
                    distribution.Room.Number, SeatLayout.Row(i), SeatLayout.Seat(i));
            }
        }
    }
}
