namespace StudentsDistribution.Shared
{
    /// <summary>Body of PUT api/subject/{id}/exam; a null start clears the schedule.</summary>
    public class ExamScheduleViewModel
    {
        public DateTime? ExamStart { get; set; }
    }
}
