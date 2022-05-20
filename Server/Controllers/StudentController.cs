using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;
using System.Diagnostics;

namespace StudentsDistribution.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentController : ControllerBase
    {
        private readonly FileService _files;
        private readonly StudentService _students;
        private readonly ILogger<StudentController> _logger;

        public StudentController(FileService files, StudentService students,
            ILogger<StudentController> logger)
        {
            _files = files;
            _students = students;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IEnumerable<Student>> GetAllAsync()
            => await _students.GetAllAsync();

        [HttpPost]
        public async Task<ActionResult<IList<UploadResult>>> AddFromExcel(
            [FromForm] IEnumerable<IFormFile> files)
        {
            var resourcePath = new Uri($"{Request.Scheme}://{Request.Host}/");
            var sw = new Stopwatch();
            int maxFilesAllowed = 3;
            long maxFileSize = 1024 * 1024 * 15;

            sw.Start();
            IList<UploadResult> uploadResults = await _files.UploadFiles(files, maxFilesAllowed, maxFileSize);
            sw.Stop();
            _logger.LogInformation("{ElapsedTime} to upload file", sw.Elapsed.TotalSeconds);

            sw.Start();
            await _students.AddFromFiles(uploadResults);
            sw.Stop();
            _logger.LogInformation("{ElapsedTime} to add students", sw.Elapsed.TotalSeconds);

            return new CreatedResult(resourcePath, uploadResults);
        }
    }
}