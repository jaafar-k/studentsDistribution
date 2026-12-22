using System.Text.Json.Serialization;

namespace StudentsDistribution.Shared
{
    public class UploadResult
    {
        public bool Uploaded { get; set; }
        public string? FileName { get; set; }
        [JsonIgnore]
        public string? StoredFileName { get; set; }
        [JsonIgnore]
        public string? Path { get; set; }
        public string? ErrorMessage { get; set; }
    }
}