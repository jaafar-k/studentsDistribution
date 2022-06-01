using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StudentsDistribution.Server.Exeptions
{
    public class NotEnoughCapacityExeption : Exception
    {
        public NotEnoughCapacityExeption(int studentsToAdd) : base($"The studnet count is slightly larger than the room capacity. You can increase the capacity of the rooms by {studentsToAdd}.")
        {

        }
    }
}
