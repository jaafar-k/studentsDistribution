using Microsoft.EntityFrameworkCore;
using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Server.Data;

public class AppDbContext : DbContext
{
    public DbSet<Room> Rooms { get; set; }
    public DbSet<Student> Students { get; set; }
    public DbSet<Subject> Subjects { get; set; }
    public DbSet<Distribution> Distributions { get; set; }

    public string DbPath { get; }
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
        var folder = Environment.SpecialFolder.LocalApplicationData;
        var path = Environment.GetFolderPath(folder);
        DbPath = Path.Join(path, "studentsDistribution.db");
    }
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        // Tests pass their own options; don't override them with the file database
        if (!options.IsConfigured)
            options.UseSqlite($"Data Source={DbPath}");
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        
    }
}
