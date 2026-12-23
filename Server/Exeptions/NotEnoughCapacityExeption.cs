using StudentsDistribution.Server.Resources;

namespace StudentsDistribution.Server.Exeptions
{
    public class NotEnoughCapacityExeption : DistributionException
    {
        public NotEnoughCapacityExeption(int missingSeats) : base(Messages.Get("NotEnoughCapacity", missingSeats)) { }

        public NotEnoughCapacityExeption(int missingSeats, string subjectName) : base(Messages.Get("SubjectNotEnoughCapacity", subjectName, missingSeats)) { }
    }
}
