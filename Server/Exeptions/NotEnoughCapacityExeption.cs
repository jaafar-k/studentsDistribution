namespace StudentsDistribution.Server.Exeptions
{
    public class NotEnoughCapacityExeption : DistributionException
    {
        public NotEnoughCapacityExeption(int missingSeats) : base($"The student count is larger than the total room capacity. Add {missingSeats} more seat(s) by adding rooms or increasing room capacity.") { }

        public NotEnoughCapacityExeption(int missingSeats, string subjectName) : base($"\"{subjectName}\" has more students than the total room capacity. Add {missingSeats} more seat(s) by adding rooms or increasing room capacity.") { }
    }
}
