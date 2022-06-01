namespace StudentsDistribution.Shared
{
    public static class MyResponse
    {
        public static MyResponse<T> Error<T>(string message, T data = default) =>
            new(data, message, true);

        public static MyResponse<T> Success<T>(T data, string message) =>
            new(data, message, false);
    }

    public class MyResponse<T>
    {
        public MyResponse(T data, string message, bool error)
        {
            Data = data;
            Message = message;
            Error = error;
        }

        public T Data { get; set; }
        public string Message { get; set; }
        public bool Error { get; set; }
    }
}
