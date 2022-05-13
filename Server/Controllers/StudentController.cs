using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

[ApiController]
[Route("api/[controller]")]
public class StudentController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<StudentController> _logger;
    private readonly StudentService _students;

    public StudentController(IWebHostEnvironment env,
        ILogger<StudentController> logger, StudentService students)
    {
        _students = students;
        _env = env;
        _logger = logger;
    }

    [HttpGet]
    public IEnumerable<Student> GetAll() => _students.GetAll();

    [HttpPost]
    public async Task<ActionResult<IList<UploadResult>>> PostFile(
        [FromForm] IEnumerable<IFormFile> files)
    {
        var sw = new Stopwatch();
        sw.Start();
        var maxAllowedFiles = 3;
        long maxFileSize = 1024 * 1024 * 15;
        var filesProcessed = 0;
        var resourcePath = new Uri($"{Request.Scheme}://{Request.Host}/");
        List<UploadResult> uploadResults = new();

        foreach (var file in files)
        {
            var uploadResult = new UploadResult();
            string trustedFileNameForFileStorage;
            var untrustedFileName = file.FileName;
            uploadResult.FileName = untrustedFileName;
            var trustedFileNameForDisplay =
                WebUtility.HtmlEncode(untrustedFileName);

            if (filesProcessed < maxAllowedFiles)
            {
                if (file.Length == 0)
                {
                    _logger.LogInformation("{FileName} length is 0 (Err: 1)",
                        trustedFileNameForDisplay);
                    uploadResult.ErrorCode = 1;
                }
                else if (file.Length > maxFileSize)
                {
                    _logger.LogInformation("{FileName} of {Length} bytes is " +
                        "larger than the limit of {Limit} bytes (Err: 2)",
                        trustedFileNameForDisplay, file.Length, maxFileSize);
                    uploadResult.ErrorCode = 2;
                }
                else
                {
                    try
                    {
                        trustedFileNameForFileStorage = Path.GetRandomFileName() + ".xlsx";
                        _logger.LogInformation(trustedFileNameForDisplay);
                        var path = Path.Combine(_env.ContentRootPath,
                            _env.EnvironmentName, "unsafe_uploads",
                            trustedFileNameForFileStorage);

                        await using FileStream fs = new(path, FileMode.Create);
                        await file.CopyToAsync(fs);

                        _logger.LogInformation("{FileName} saved at {Path}",
                            trustedFileNameForDisplay, path);

                        uploadResult.Uploaded = true;
                        uploadResult.StoredFileName = trustedFileNameForFileStorage;
                        await _students.seedStudents(new(path));
                    }
                    catch (IOException ex)
                    {
                        _logger.LogError("{FileName} error on upload (Err: 3): {Message}",
                            trustedFileNameForDisplay, ex.Message);
                        uploadResult.ErrorCode = 3;
                    }
                }

                filesProcessed++;
            }
            else
            {
                _logger.LogInformation("{FileName} not uploaded because the " +
                    "request exceeded the allowed {Count} of files (Err: 4)",
                    trustedFileNameForDisplay, maxAllowedFiles);
                uploadResult.ErrorCode = 4;
            }

            uploadResults.Add(uploadResult);

        }
        _logger.LogInformation("{ElapsedTime} to process the excel", sw.Elapsed.TotalSeconds);
        sw.Stop();
        return new CreatedResult(resourcePath, uploadResults);
    }
}