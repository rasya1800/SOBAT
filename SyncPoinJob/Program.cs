using System.Net.Http;
using System.Text;
using System.Text.Json;

internal class Program
{
    static async Task<int> Main(string[] args)
    {
        // Argumen > ENV > default
        string url = GetArg(args, "--url") ?? Environment.GetEnvironmentVariable("SYNCPOIN_URL")
                     ?? "http://192.168.1.33/SOBAT/api/Points/sync_product";
        string body = GetArg(args, "--body") ?? Environment.GetEnvironmentVariable("SYNCPOIN_BODY")
                     ?? "{}";
        int timeoutS = int.TryParse(GetArg(args, "--timeout"), out var t) ? t :
                       (int.TryParse(Environment.GetEnvironmentVariable("SYNCPOIN_TIMEOUT"), out var te) ? te : 60);
        int maxRetry = int.TryParse(GetArg(args, "--retry"), out var r) ? r :
                       (int.TryParse(Environment.GetEnvironmentVariable("SYNCPOIN_RETRY"), out var re) ? re : 2);

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutS) };

        try
        {
            var content = new StringContent(body, Encoding.UTF8, "application/json");
            int attempt = 0;
            while (true)
            {
                attempt++;
                var start = DateTimeOffset.Now;
                try
                {
                    using var resp = await http.PostAsync(url, content);
                    var text = await resp.Content.ReadAsStringAsync();
                    Console.WriteLine($"time: {start:O}");
                    Console.WriteLine($"url:  {url}");
                    Console.WriteLine($"code: {(int)resp.StatusCode} ({resp.ReasonPhrase})");
                    Console.WriteLine($"body: {text}");
                    return resp.IsSuccessStatusCode ? 0 : 2;
                }
                catch (TaskCanceledException ex) when (!ex.CancellationToken.IsCancellationRequested)
                {
                    // timeout
                    Console.Error.WriteLine($"timeout: attempt {attempt} - {ex.Message}");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine($"error: attempt {attempt} - {ex.Message}");
                }

                if (attempt > maxRetry) break;

                // exponential backoff: 1s, 2s, 4s...
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
                await Task.Delay(delay);
            }

            return 1; // habis retry masih gagal
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("fatal: " + ex.Message);
            return 1;
        }
    }

    static string? GetArg(string[] args, string key)
    {
        var i = Array.IndexOf(args, key);
        return (i >= 0 && i + 1 < args.Length) ? args[i + 1] : null;
    }
}
