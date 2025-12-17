using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Extensions.Timer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using Azure.Identity;
using Azure.Core;
using System.Data;

public class Jobs
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<Jobs> _log;
    public Jobs(IConfiguration cfg, ILogger<Jobs> log) { _cfg = cfg; _log = log; }

    [Function("PointEvery30Sec")]
    public async Task Run([TimerTrigger("%PointEvery30SecCron%")] TimerInfo t, FunctionContext ctx)
    {
        var connStr =
            _cfg.GetConnectionString("Default") ??
            _cfg.GetConnectionString("DefaultConnection") ??
            _cfg["Sql:ConnectionString"];

        var useMsi = bool.TryParse(_cfg["Sql:UseManagedIdentity"], out var b) && b;

        using var conn = new SqlConnection(connStr);

        // Managed Identity (opsional)
        if (useMsi)
        {
            var csb = new SqlConnectionStringBuilder(connStr);
            var token = await new DefaultAzureCredential()
                .GetTokenAsync(new TokenRequestContext(new[] { "https://database.windows.net/.default" }),
                               ctx.CancellationToken);
            conn.AccessToken = token.Token;
            conn.ConnectionString =
                $"Server={csb.DataSource};Database={csb.InitialCatalog};Encrypt=true;TrustServerCertificate=false;Connection Timeout=30;";
        }



        await conn.OpenAsync(ctx.CancellationToken);

        // Cegah overlap saat scale-out
        var sql = @"
DECLARE @r int;
EXEC @r = sp_getapplock @Resource = N'JOB:SP_SOB_JOB_POINT', @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 0;
IF (@r < 0) RETURN;
EXEC dbo.SP_SOB_JOB_POINT;";

        using var cmd = new SqlCommand(sql, conn) { CommandType = CommandType.Text, CommandTimeout = 300 };

        _log.LogInformation("Menjalankan SP_SOB_JOB_POINT...");
        var rows = await cmd.ExecuteNonQueryAsync(ctx.CancellationToken);
        _log.LogInformation("Selesai SP_SOB_JOB_POINT. Rows: {rows}", rows);
    }


    //[Function("DailySOBJob")]
    //public Task RunDaily([TimerTrigger("0 5 0 * * *")] TimerInfo t, FunctionContext ctx)
    //=> _runner.ExecAsync("dbo.SP_SOB_JOB", ctx.CancellationToken); // atau copy pola di atas


}
