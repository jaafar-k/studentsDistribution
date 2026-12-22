using Microsoft.AspNetCore.Mvc;

using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Services;
using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubjectController : ControllerBase
    {
        private readonly SubjectService _subjects;
        private readonly FileService _files;

        public SubjectController(SubjectService subjects, FileService files)
        {
            _subjects = subjects;
            _files = files;
        }

        [HttpGet]
        public async Task<MyResponse<IList<Subject>>> GetAllAsync(CancellationToken cancellationToken)
        {
            var subjects = await _subjects.GetAll(cancellationToken);
            return MyResponse.Success(subjects, "Loaded Subjects");
        }

        //[HttpGet("{id}")]
        //public async Task DistributeStudents(int id, CancellationToken cancellationToken) 
        //    => await _subjects.DistrubuteAsync(id, cancellationToken);

        [HttpPost]
        public async Task<MyResponse<IList<UploadResult>>> AddFromExcel(
            [FromForm] IEnumerable<IFormFile> files, CancellationToken cancellationToken)
        {
            int maxFilesAllowed = 3;
            long maxFileSize = 1024 * 1024 * 15;

            IList<UploadResult> uploadResults = await _files.UploadFiles(files, maxFilesAllowed, maxFileSize);

            try
            {
                if (uploadResults.Count == 0)
                    throw new DistributionException("Import failed. No files were received.");

                var uploadErrors = uploadResults.Where(r => !r.Uploaded).Select(r => r.ErrorMessage).ToList();
                if (uploadErrors.Count > 0)
                    throw new DistributionException("Import failed. No data was changed.\n" + string.Join("\n", uploadErrors));

                await _subjects.AddFromFiles(uploadResults, cancellationToken);

                return MyResponse.Success(uploadResults, "Imported " + uploadResults.Count + " file(s)");
            }
            finally
            {
                _files.Delete(uploadResults);
            }
        }

        [HttpGet("export")]
        public async Task<FileContentResult> ExportToExcelAsync(CancellationToken cancellationToken)
        {
            var bytes = await _subjects.ExportToExcelAsync(cancellationToken);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "export_" + DateTime.Now.ToString("yy_MM_dd_H_mm_ss") + ".xlsx");
        }
    }
}
