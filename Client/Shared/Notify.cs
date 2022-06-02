using Radzen;

namespace StudentsDistribution.Client.Shared
{
    public static class Notification
    {
        public static NotificationMessage GetMessage(bool error, string message)
        {
            return new()
            {
                Severity = error ? NotificationSeverity.Error : NotificationSeverity.Success,
                Summary = message,
                Duration = error ? 5000 : 1500
            };
        }
    }
}
