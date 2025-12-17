using Google.Apis.Auth.OAuth2;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace sobat_backend.Services
{
    public class FcmService
    {
        private readonly HttpClient _httpClient;
        private readonly string _projectId;
        private readonly GoogleCredential _credential;

        public FcmService(HttpClient httpClient, IConfiguration cfg)
        {
            _httpClient = httpClient;

            // 🔹 Ambil path ke file service account dari appsettings.json
            var path = cfg["FcmConfig:ServiceAccountFile"]
                ?? throw new Exception("Path FcmConfig:ServiceAccountFile belum diatur di appsettings.json");

            // 🔹 Buat credential dari file JSON
            _credential = GoogleCredential.FromFile(path)
                .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");

            // 🔹 Baca project_id dari file
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            _projectId = doc.RootElement.GetProperty("project_id").GetString()
                ?? throw new Exception("project_id tidak ditemukan di file service account.");
        }

        public async Task<bool> SendAsync(string token, string title, string body, object? data = null)
        {
            if (string.IsNullOrEmpty(token))
            {
                Console.WriteLine("[FCM] Token kosong, skip pengiriman.");
                return false;
            }

            try
            {
                // 🔹 Ambil access token
                var accessToken = await _credential.UnderlyingCredential.GetAccessTokenForRequestAsync();

                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                // 🔹 Pastikan data dikonversi ke dictionary
                object finalData;
                if (data is Dictionary<string, string> dict)
                    finalData = dict;
                else if (data is string str)
                    finalData = new Dictionary<string, string> { { "message", str } };
                else
                    finalData = new { };

                // 🔹 Bentuk payload FCM v1
                var payload = new
                {
                    message = new
                    {
                        token,
                        notification = new
                        {
                            title,
                            body
                        },
                        data = finalData
                    }
                };

                var url = $"https://fcm.googleapis.com/v1/projects/{_projectId}/messages:send";

                var resp = await _httpClient.PostAsJsonAsync(url, payload);
                var text = await resp.Content.ReadAsStringAsync();

                Console.WriteLine($"[FCM] Response {resp.StatusCode}: {text}");

                return resp.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FCM] Error: {ex.Message}");
                return false;
            }
        }
    }
}
