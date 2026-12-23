using System.Globalization;
using System.Runtime.CompilerServices;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using OfficeOpenXml;

using StudentsDistribution.Server.Data;
using StudentsDistribution.Server.Models;

namespace StudentsDistribution.Tests;

internal static class TestSetup
{
    // Program.cs sets the license at startup; tests never run Program.cs.
    // English UI culture so message assertions don't depend on the machine's language.
    [ModuleInitializer]
    internal static void Init()
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en");
    }
}

/// <summary>In-memory SQLite database with the real schema and foreign keys enforced.</summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public TestDb()
    {
        _connection.Open();
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    // Each call is a separate context, so assertions read from the database, not the change tracker
    public AppDbContext NewContext()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    public static List<Student> Students(string language, int count, string prefix)
        => Enumerable.Range(1, count).Select(i => new Student($"{prefix}{i}", language)).ToList();

    public Subject AddSubject(string english, IEnumerable<Student> students, string semester = "S1")
    {
        using var context = NewContext();
        var subject = new Subject
        {
            Address = "A",
            Semester = semester,
            EnglishName = english,
            FrenchName = english + " FR",
            Students = students.ToList()
        };
        context.Subjects.Add(subject);
        context.SaveChanges();
        return subject;
    }

    public void AddRooms(params (ushort number, ushort capacity)[] rooms)
    {
        using var context = NewContext();
        context.Rooms.AddRange(rooms.Select(r => new Room { Number = r.number, Capacity = r.capacity }));
        context.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();
}
