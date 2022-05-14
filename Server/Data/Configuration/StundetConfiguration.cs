using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Server.Data.Configuration
{
    public class StundetConfiguration : IEntityTypeConfiguration<Student>
    {
        public void Configure(EntityTypeBuilder<Student> builder)
        {
            builder.HasKey(s => s.Id);
            builder.HasOne(s=>s.Room).WithMany(s=> s.Students).HasForeignKey(s=>s.Id);
        }
    }
}
