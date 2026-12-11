using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using riglink.Options;

namespace riglink.Services
{
    public class MsiClient
    {
        private readonly HttpClient _http;

        public MsiClient(HttpClient http, IOptions<MsiRemoteOptions> options)
        {
            _http = http;
            var o = options.Value;

            _http.BaseAddress = new Uri(o.BaseUrl);
            _http.Timeout = TimeSpan.FromSeconds(3);

            var credentials = Convert.ToBase64String(
                Encoding.UTF8.GetBytes($"{o.Username}:{o.Password}"));
            _http.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Basic", credentials);
        }

        public async Task<string> GetRawXmlAsync(CancellationToken ct = default)
        {
            return await _http.GetStringAsync("mahm", ct);
        }
    }
}
