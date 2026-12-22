using System.Net.Http.Json;
using System.Text.Json;

using StudentsDistribution.Shared;

namespace StudentsDistribution.Client.Shared
{
    public static class HttpResponseExtensions
    {
        /// <summary>
        /// Reads a MyResponse body for both success and error status codes. The server sends MyResponse JSON
        /// for handled errors too; anything unreadable becomes an error response with the HTTP status.
        /// </summary>
        public static async Task<MyResponse<T>> ReadMyResponseAsync<T>(this HttpResponseMessage response)
        {
            try
            {
                var result = await response.Content.ReadFromJsonAsync<MyResponse<T>>();
                if (result is not null)
                {
                    // A non-success status always means failure, even if the body forgot to say so
                    if (!response.IsSuccessStatusCode)
                        result.Error = true;
                    return result;
                }
            }
            catch (JsonException) { }
            catch (NotSupportedException) { }

            return MyResponse.Error<T>(response.IsSuccessStatusCode
                ? "Unexpected response from the server."
                : $"Request failed: {(int)response.StatusCode} {response.ReasonPhrase}");
        }
    }
}
