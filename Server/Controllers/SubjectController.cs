using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StudentsDistribution.Client.Pages;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;
using System.Diagnostics;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubjectController : ControllerBase
    {
        private readonly SubjectService _subjects;
        private readonly FileService _files;
        private readonly ILogger<SubjectController> _logger;

        public SubjectController(SubjectService subjects, FileService files, ILogger<SubjectController> logger)
        {
            _subjects = subjects;
            _files = files;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IList<Subject>> GetAllAsync(CancellationToken cancellationToken)
        {
            Stopwatch sw = new();
            sw.Start();
            var subjects = await _subjects.GetAll(cancellationToken);
            sw.Stop();
            _logger.LogInformation("SUBJECTS TOOK " + sw.ElapsedMilliseconds);
            return subjects;
        }

        //[HttpGet("{id}")]
        //public async Task DistributeStudents(int id, CancellationToken cancellationToken) 
        //    => await _subjects.DistrubuteAsync(id, cancellationToken);

        [HttpPost]
        public async Task<ActionResult<IList<UploadResult>>> AddFromExcel(
            [FromForm] IEnumerable<IFormFile> files)
        {
            int maxFilesAllowed = 3;
            long maxFileSize = 1024 * 1024 * 15;
            var resourcePath = new Uri($"{Request.Scheme}://{Request.Host}/");

            IList<UploadResult> uploadResults = await _files.UploadFiles(files, maxFilesAllowed, maxFileSize);

            await _subjects.AddFromFiles(uploadResults);

            return new CreatedResult(resourcePath, uploadResults);
        }
    }
}
