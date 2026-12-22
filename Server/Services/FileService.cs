using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Services
{
    public class FileService
    {
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileService> _logger;

        public FileService(IWebHostEnvironment environment, ILogger<FileService> logger)
        {
            _environment = environment;
            _logger = logger;
        }

        public async Task<IList<UploadResult>> UploadFiles(IEnumerable<IFormFile> files, int maxFilesAllowed, long maxFileSize)
        {
            var filesProcessed = 0;
            List<UploadResult> uploadResults = new();

            try
            {
                foreach (var file in files)
                {
                    UploadResult uploadResult;
                    if (filesProcessed < maxFilesAllowed)
                    {
                        uploadResult = await uploadFile(file, maxFileSize);
                        filesProcessed++;
                    }
                    else
                        uploadResult = new()
                        {
                            FileName = file.FileName,
                            ErrorMessage = $"\"{file.FileName}\" not uploaded because the request exceeded the allowed number of files ({maxFilesAllowed})"
                        };

                    uploadResults.Add(uploadResult);
                }
            }
            catch
            {
                // Caller never receives the results, so it can't clean up already saved files
                Delete(uploadResults);
                throw;
            }

            return uploadResults;
        }

        public void Delete(IEnumerable<UploadResult> uploadResults)
        {
            foreach (var uploadResult in uploadResults)
                if (uploadResult.Path is not null)
                    deleteFile(uploadResult.Path);
        }

        private void deleteFile(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Failed to delete uploaded file {Path}", path);
            }
        }

        private async Task<UploadResult> uploadFile(IFormFile file, long maxFileSize)
        {
            var displayFileName = $"\"{file.FileName}\"";

            UploadResult uploadResult = new();

            uploadResult.FileName = file.FileName;

            if (file.Length == 0)
                uploadResult.ErrorMessage = displayFileName + " is empty";
            else if (file.Length > maxFileSize)
                uploadResult.ErrorMessage = displayFileName + " (" + file.Length + " bytes) is larger than file size limit (" + maxFileSize + " bytes)";
            else
            {
                try
                {
                    var directory = Path.Combine(_environment.ContentRootPath, _environment.EnvironmentName, "unsafe_uploads");
                    Directory.CreateDirectory(directory);
                    var filename = Path.GetRandomFileName() + ".xlsx";
                    var path = Path.Combine(directory, filename);

                    try
                    {
                        await using FileStream fileStream = new(path, FileMode.Create);
                        await file.CopyToAsync(fileStream);
                    }
                    catch
                    {
                        deleteFile(path);
                        throw;
                    }

                    uploadResult.Path = path;
                    uploadResult.StoredFileName = filename;
                    uploadResult.Uploaded = true;
                }
                catch (IOException ex)
                {
                    uploadResult.ErrorMessage = "Error uploading " + displayFileName + ": " + ex.Message;
                }
            }
            return uploadResult;
        }
    }
}
