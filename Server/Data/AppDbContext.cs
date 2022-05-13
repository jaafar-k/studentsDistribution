using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Server.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Room> Rooms{ get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Subject> Subjects{ get; set; }

        public string DbPath { get; }
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
            var folder = Environment.SpecialFolder.LocalApplicationData;
            var path = Environment.GetFolderPath(folder);
            DbPath = Path.Join(path, "studentsDistribution.db");
        }
        protected override void OnConfiguring(DbContextOptionsBuilder options)
       => options.UseSqlite($"Data Source={DbPath}");
        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{

        //    modelBuilder.ApplyConfigurationsFromAssembly(typeof(EntityConfigurations.RoomConfiguration).Assembly);
        //}
    }
}
