namespace StudentsDistribution.Server.Exeptions
{
    public class NoEmptyRoomsExeption : Exception
    {
        public NoEmptyRoomsExeption() : base("There are no rooms. Add a room.") { }
    }
}
