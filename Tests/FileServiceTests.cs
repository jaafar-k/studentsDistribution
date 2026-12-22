using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Tests;

public class FileServiceTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("sd-tests").FullName;
    private readonly FileService _service;

    public FileServiceTests()
    {
        _service = new FileService(new FakeEnvironment { ContentRootPath = _dir }, NullLogger<FileService>.Instance);
    }

    public void Dispose() => Directory.Delete(_dir, true);

    private static FormFile File(string name, string content = "data")
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "files", name);
    }

    [Fact]
    public async Task Delete_RemovesUploadedFiles()
    {
        var results = await _service.UploadFiles(new[] { File("a.xlsx"), File("b.xlsx") }, 3, 1024);

        Assert.All(results, r => Assert.True(System.IO.File.Exists(r.Path)));

        _service.Delete(results);

        Assert.All(results, r => Assert.False(System.IO.File.Exists(r.Path)));
        Assert.Empty(Directory.GetFiles(Path.Combine(_dir, "Test", "unsafe_uploads")));
    }

    [Fact]
    public async Task Delete_IncludesSavedFilesWhenAnotherFileFailedValidation()
    {
        var results = await _service.UploadFiles(new[] { File("a.xlsx"), File("empty.xlsx", "") }, 3, 1024);

        Assert.True(results[0].Uploaded);
        Assert.False(results[1].Uploaded);

        _service.Delete(results);

        Assert.Empty(Directory.GetFiles(Path.Combine(_dir, "Test", "unsafe_uploads")));
    }

    [Fact]
    public void Serialize_OmitsServerPathAndStoredFileName()
    {
        var result = new UploadResult
        {
            Uploaded = true,
            FileName = "a.xlsx",
            StoredFileName = "secret.xlsx",
            Path = @"C:\server\unsafe_uploads\secret.xlsx",
        };

        var json = JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain("secret", json);
        Assert.DoesNotContain("path", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("storedFileName", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"fileName\":\"a.xlsx\"", json);
    }

    private class FakeEnvironment : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = "";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "Test";
    }
}
