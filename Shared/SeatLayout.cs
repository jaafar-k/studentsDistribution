namespace StudentsDistribution.Shared
{
    public static class SeatLayout
    {
        /// <summary>
        /// Reassigns students to the occupied seats (empty seats stay where they are) so that consecutive
        /// students in reading order speak different languages. With the default layout in a 5-column
        /// grid this separates left/right neighbours and the students directly in front/behind.
        /// The largest language group is the base; everyone else is spread evenly between its students.
        /// Each group keeps its current relative order, so applying it twice changes nothing.
        /// </summary>
        public static List<T?> AlternateLanguages<T>(IReadOnlyList<T?> seats, Func<T, string?> language) where T : class
        {
            var occupied = Enumerable.Range(0, seats.Count).Where(i => seats[i] is not null).ToList();
            var students = occupied.Select(i => seats[i]!).ToList();
            var result = seats.ToList();
            if (students.Count == 0)
                return result;

            // Ties go to the group seen first, so the first seat keeps its language
            var majority = students
                .Select((s, i) => (Key: Normalize(language(s)), Index: i))
                .GroupBy(x => x.Key)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.First().Index)
                .First().Key;
            var inMajority = students.Where(s => Normalize(language(s)) == majority).ToList();
            var others = students.Where(s => Normalize(language(s)) != majority).ToList();
            var (main, spread) = inMajority.Count >= others.Count ? (inMajority, others) : (others, inMajority);

            var marked = Interleave(students.Count, spread.Count);
            int a = 0, b = 0;
            for (int k = 0; k < occupied.Count; k++)
                result[occupied[k]] = marked[k] ? spread[b++] : main[a++];
            return result;
        }

        /// <summary>
        /// Marks <paramref name="count"/> of <paramref name="total"/> slots, centred in equal intervals.
        /// When count &lt;= total / 2 no two marked slots are adjacent.
        /// </summary>
        public static bool[] Interleave(int total, int count)
        {
            var marked = new bool[total];
            for (int j = 0; j < count; j++)
                marked[(2 * j + 1) * total / (2 * count)] = true;
            return marked;
        }

        static string Normalize(string? language) => language?.Trim().ToUpperInvariant() ?? "";
    }
}
