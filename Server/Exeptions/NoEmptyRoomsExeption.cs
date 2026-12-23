using StudentsDistribution.Server.Resources;

namespace StudentsDistribution.Server.Exeptions
{
    public class NoEmptyRoomsExeption : DistributionException
    {
        public NoEmptyRoomsExeption() : base(Messages.Get("NoRooms")) { }
    }
}
