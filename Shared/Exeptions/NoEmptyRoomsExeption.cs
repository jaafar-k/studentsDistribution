using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StudentsDistribution.Shared.Exeptions
{
    public class NoEmptyRoomsExeption : Exception
    {
        public NoEmptyRoomsExeption() : base("No empty rooms. Add a room.")
        {

        }
    }
}
