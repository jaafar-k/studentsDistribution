namespace StudentsDistribution.Server.Exeptions
{
    public class NotEnoughCapacityExeption : DistributionException
    {
        public NotEnoughCapacityExeption(int studentsToAdd) : base($"The studnet count is slightly larger than the room capacity. You can increase the capacity of the rooms by {studentsToAdd}.") { }
    }
}
