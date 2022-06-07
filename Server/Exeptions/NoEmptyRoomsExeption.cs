namespace StudentsDistribution.Server.Exeptions
{
    public class NoEmptyRoomsExeption : DistributionException
    {
        public NoEmptyRoomsExeption() : base("There are no rooms. Add a room.") { }
    }
}
