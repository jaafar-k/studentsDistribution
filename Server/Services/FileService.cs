using StudentsDistribution.Shared;

namespace StudentsDistribution.Server.Services
{
    public class FileService
    {
        private readonly IWebHostEnvironment _environment;

        public FileService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<IList<UploadResult>> UploadFiles(IEnumerable<IFormFile> files, int maxFilesAllowed, long maxFileSize)
        {
            var filesProcessed = 0;
            List<UploadResult> uploadResults = new();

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

            return uploadResults;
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

                    await using FileStream fileStream = new(path, FileMode.Create);
                    await file.CopyToAsync(fileStream);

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
