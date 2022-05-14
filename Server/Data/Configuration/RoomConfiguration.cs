using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Server.Data.Configuration
{
    public class RoomConfiguration : IEntityTypeConfiguration<Room>
    {
        public void Configure(EntityTypeBuilder<Room> builder)
        {
            builder.HasKey(r => r.Id);
            builder.HasMany(r => r.Students).WithOne(r => r.Room).HasForeignKey(r=>r.Id);
        }

    }
}
