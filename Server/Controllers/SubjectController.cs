using Microsoft.AspNetCore.Mvc;

using StudentsDistribution.Server.Exeptions;
using StudentsDistribution.Server.Models;
using StudentsDistribution.Server.Resources;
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
            return MyResponse.Success(subjects, Messages.Get("LoadedSubjects"));
        }

        [HttpPut("{id}/exam")]
        public async Task<MyResponse<DateTime?>> PutExamAsync(int id, ExamScheduleViewModel schedule, CancellationToken cancellationToken)
        {
            var examStart = await _subjects.SetExamStartAsync(id, schedule.ExamStart, cancellationToken);
            return MyResponse.Success(examStart, Messages.Get(examStart is null ? "ClearedExamDate" : "SavedExamDate"));
        }

        //[HttpGet("{id}")]
        //public async Task DistributeStudents(int id, CancellationToken cancellationToken) 
        //    => await _subjects.DistrubuteAsync(id, cancellationToken);

        [HttpPost]
        public async Task<MyResponse<IList<UploadResult>>> AddFromExcel(
            [FromForm] IEnumerable<IFormFile> files, CancellationToken cancellationToken)
        {
            var uploadResults = await withUploadedFiles(files, async uploads =>
            {
                await _subjects.AddFromFiles(uploads, cancellationToken);
                return uploads;
            });
            return MyResponse.Success(uploadResults, Messages.Get("ImportedFiles", uploadResults.Count));
        }

        [HttpPost("preview")]
        public async Task<MyResponse<ImportPreview>> PreviewExcel(
            [FromForm] IEnumerable<IFormFile> files, CancellationToken cancellationToken)
        {
            var preview = await withUploadedFiles(files, uploads => _subjects.PreviewFiles(uploads, cancellationToken));
            return MyResponse.Success(preview, Messages.Get(preview.Errors.Count == 0 ? "FilesValid" : "FilesHaveProblems"));
        }

        [HttpGet("template")]
        public FileContentResult DownloadTemplate()
            => File(SubjectService.CreateTemplate(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "subjects_template.xlsx");

        // Saves the uploads, rejects the request if any upload failed, and always deletes the saved files
        private async Task<T> withUploadedFiles<T>(IEnumerable<IFormFile> files, Func<IList<UploadResult>, Task<T>> process)
        {
            int maxFilesAllowed = 3;
            long maxFileSize = 1024 * 1024 * 15;

            IList<UploadResult> uploadResults = await _files.UploadFiles(files, maxFilesAllowed, maxFileSize);

            try
            {
                if (uploadResults.Count == 0)
                    throw new DistributionException(Messages.Get("ImportNoFiles"));

                var uploadErrors = uploadResults.Where(r => !r.Uploaded).Select(r => r.ErrorMessage).ToList();
                if (uploadErrors.Count > 0)
                    throw new DistributionException(Messages.Get("ImportFailed") + "\n" + string.Join("\n", uploadErrors));

                return await process(uploadResults);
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
