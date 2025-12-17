using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using sobat_backend.Data;
using sobat_backend.Models;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection; // penting

namespace sobat_backend.Workers
{
    public class EmailAdminWorker : BackgroundService
    {
        private readonly ILogger<EmailAdminWorker> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IServiceScopeFactory _scopeFactory; // ✅ tambahkan

        public EmailAdminWorker(ILogger<EmailAdminWorker> logger, IHttpClientFactory httpClientFactory,IServiceScopeFactory sc)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _scopeFactory = sc;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var client = _httpClientFactory.CreateClient();

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Hitung waktu menuju jam 00:00 berikutnya
                    var now = DateTime.Now;
                    var nextRun = now.Date.AddDays(1); // jam 00:00 hari berikutnya
                    var delay = nextRun - now;

                    // untuk testing cepat (1 menit)
                    //var delay = TimeSpan.FromMinutes(1);

                    _logger.LogInformation("[Worker] Sekarang: {now}, job akan dijalankan pada: {nextRun} (delay: {hours} jam)",
                        now, nextRun, delay.TotalHours.ToString("N2"));

                    // Tunggu sampai jam 12 malam
                    await Task.Delay(delay, stoppingToken);

                    // Jalankan job-job harian
                    await RunDailyJobsAsync(client);
                }
                catch (TaskCanceledException)
                {
                    break; // worker berhenti normal
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[Worker] Error dalam loop utama.");
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); // retry sebentar
                }
            }
        }

        private async Task RunDailyJobsAsync(HttpClient client)
        {
            await LogToDatabaseAsync("WORKER_START", "INFO", $"Memulai job harian pada {DateTime.Now}");

            await RunEmailAdminJobAsync(client);
            await RunSyncProductJobAsync(client);
            await RunSobJobAsync(client);
            await RunSobJobPointAsync(client);
            await RunUnblockAccountJobAsync(client);

            await LogToDatabaseAsync("WORKER_END", "INFO", $"Semua job harian selesai pada {DateTime.Now}");

        }


        // ==============================================================
        // JOB 1️⃣ - Send Email Admin
        // ==============================================================
        private async Task RunEmailAdminJobAsync(HttpClient client)
        {
            const string jobName = "send_email_admin";
            var url = "https://acum-sobat-dev.azurewebsites.net/api/Points/send_email_admin";

            try
            {
                var response = await client.PostAsync(url, null);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    await LogToDatabaseAsync(jobName, "SUCCESS", "Email admin terkirim.", body);
                else
                    await LogToDatabaseAsync(jobName, "FAILED", $"Gagal kirim email admin ({response.StatusCode})", body);
            }
            catch (Exception ex)
            {
                await LogToDatabaseAsync(jobName, "FAILED", ex.Message);
            }
        }

        // ==============================================================
        // JOB 2️⃣ - Sync Product
        // ==============================================================
        private async Task RunSyncProductJobAsync(HttpClient client)
        {
            const string jobName = "sync_product";
            var url = "https://acum-sobat-dev.azurewebsites.net/api/Points/sync_product";

            try
            {
                var response = await client.PostAsync(url, null);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    await LogToDatabaseAsync(jobName, "SUCCESS", "Sync Product selesai.", $"{response.StatusCode}");
                else
                    await LogToDatabaseAsync(jobName, "FAILED", $"Gagal sync product ({response.StatusCode})", body);
            }
            catch (Exception ex)
            {
                await LogToDatabaseAsync(jobName, "FAILED", ex.Message);
            }
        }

        // ==============================================================
        // JOB 3️⃣ - Run SP_SOB_JOB
        // ==============================================================
        private async Task RunSobJobAsync(HttpClient client)
        {
            const string jobName = "run_job";
            var url = "https://acum-sobat-dev.azurewebsites.net/api/Points/run_job";

            try
            {
                var response = await client.PostAsync(url, null);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    await LogToDatabaseAsync(jobName, "SUCCESS", "SP_SOB_JOB berhasil dijalankan.", body);
                else
                    await LogToDatabaseAsync(jobName, "FAILED", $"SP_SOB_JOB gagal ({response.StatusCode})", body);
            }
            catch (Exception ex)
            {
                await LogToDatabaseAsync(jobName, "FAILED", ex.Message);
            }
        }

        // ==============================================================
        // JOB 4️⃣ - Run SP_SOB_JOB_POINT
        // ==============================================================
        private async Task RunSobJobPointAsync(HttpClient client)
        {
            const string jobName = "run_job_point";
            var url = "https://acum-sobat-dev.azurewebsites.net/api/Points/run_job_point";

            try
            {
                var response = await client.PostAsync(url, null);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    await LogToDatabaseAsync(jobName, "SUCCESS", "SP_SOB_JOB_POINT berhasil dijalankan.", body);
                else
                    await LogToDatabaseAsync(jobName, "FAILED", $"SP_SOB_JOB_POINT gagal ({response.StatusCode})", body);
            }
            catch (Exception ex)
            {
                await LogToDatabaseAsync(jobName, "FAILED", ex.Message);
            }
        }

        // ==============================================================
        // JOB 5️⃣ - Unblock Akun
        // ==============================================================
        private async Task RunUnblockAccountJobAsync(HttpClient client)
        {
            const string jobName = "auth_unblock_accounts";
            var url = "https://acum-sobat-dev.azurewebsites.net/api/Auth/auth_unblock_accounts";

            try
            {
                var response = await client.PostAsync(url, null);
                var body = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                    await LogToDatabaseAsync(jobName, "SUCCESS", "Unblock account selesai.", body);
                else
                    await LogToDatabaseAsync(jobName, "FAILED", $"Unblock account gagal ({response.StatusCode})", body);
            }
            catch (Exception ex)
            {
                await LogToDatabaseAsync(jobName, "FAILED", ex.Message);
            }
        }

        //worker log
        private async Task LogToDatabaseAsync(string jobName, string status, string message, string? responseBody = null)
        {
            try
            {
                using var scope =_scopeFactory.CreateScope(); // pastikan ada scope
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var log = new M_SOB_WORKER_LOG
                {
                    WORKER_NAME = nameof(EmailAdminWorker),
                    JOB_NAME = jobName,
                    STATUS = status,
                    MESSAGE = message,
                    RESPONSE_BODY = responseBody,
                    START_TIME = DateTime.Now,
                    END_TIME = DateTime.Now,
                    CREATED_AT = DateTime.Now
                };

                db.M_SOB_WORKER_LOG.Add(log);
                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[Worker] Gagal menyimpan log ke database.");
            }
        }


    }
}
