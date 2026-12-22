using System.Text.Json.Serialization;

namespace StudentsDistribution.Shared
{
    /// <summary>What an import would read from the files and what it would replace. Nothing is saved.</summary>
    public class ImportPreview
    {
        public List<ImportFilePreview> Files { get; set; } = new();
        public List<string> Errors { get; set; } = new();

        public int CurrentSubjects { get; set; }
        public int CurrentStudents { get; set; }
        public int CurrentDistributions { get; set; }

        [JsonIgnore]
        public int NewSubjects => Files.Sum(f => f.Subjects);
        [JsonIgnore]
        public int NewStudents => Files.Sum(f => f.EnglishStudents + f.FrenchStudents);
    }

    public class ImportFilePreview
    {
        public string? FileName { get; set; }
        public List<string> Semesters { get; set; } = new();
        public int Subjects { get; set; }
        public int EnglishStudents { get; set; }
        public int FrenchStudents { get; set; }
    }
}
