namespace StudentsDistribution.Shared
{
    public class UploadResult
    {
        public bool Uploaded { get; set; }
        public string? FileName { get; set; }
        public string? StoredFileName { get; set; }
        public string? Path { get; set; }
        public string? ErrorMessage { get; set; }
    }
}