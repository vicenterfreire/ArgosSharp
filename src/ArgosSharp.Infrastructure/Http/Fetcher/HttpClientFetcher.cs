using System.Text;
using System.Text.Json;
using ArgosSharp.Application.Interfaces.Fetcher;

namespace ArgosSharp.Infrastructure.Http.Fetcher
{
    public class HttpClientFetcher(HttpClient httpClient) : IHttpFetcher
    {
        /// <inheritdoc cref="IHttpFetcher" />
        public async Task<string> GetStringAsync(string url)
        {
            var response = await httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<string> PostStringAsync(string url, object payload)
        {
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync();
        }
    }
}
