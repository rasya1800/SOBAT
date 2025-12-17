using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using sobat_backend.Config;
using sobat_backend.Data;
using sobat_backend.Services;
using sobat_backend.Workers;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// ---- CORS: origin spesifik + allow credentials
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AppCors", p =>
    {
        if (allowedOrigins.Length > 0)
            p.WithOrigins(allowedOrigins)
             .AllowAnyHeader()
             .AllowAnyMethod()
             .AllowCredentials(); // pakai kalau kirim cookie/credentials
        else
            p.AllowAnyOrigin()
             .AllowAnyHeader()
             .AllowAnyMethod();   // tanpa credentials
    });
    options.AddPolicy("FlutterDev", policy =>
    {
        policy
            // izinkan semua header & method (termasuk Authorization + preflight)
            .AllowAnyHeader()
            .AllowAnyMethod()
            // izinkan origin Flutter web dev
            .SetIsOriginAllowed(origin =>
            {
                // allow semua port di localhost, dan subnet kantor jika perlu
                var uri = new Uri(origin);
                return uri.Host == "localhost"
                       || uri.Host.StartsWith("192.168.16."); // sesuaikan LAN-mu
            });
        // .AllowCredentials(); // hanya perlu jika kamu pakai COOKIE. 
        // Untuk bearer token di header, TIDAK perlu credentials.
    });
});

// Kestrel (sesuai punyamu)
builder.WebHost.ConfigureKestrel(o =>
{
    o.ListenAnyIP(5106);
    o.ListenLocalhost(7197, lo => lo.UseHttps());
});

// DbContext
var conn = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlServer(conn).EnableDetailedErrors().EnableSensitiveDataLogging());

builder.Services.AddDbContext<LocalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Local")));

builder.Services.AddDbContext<WaApiContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("WAAPI")));

//services
builder.Services.AddScoped<AyoConnectService>();
builder.Services.AddScoped<WaService>();
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.AddTransient<MailService>();

// MVC & Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Razor Pages + Session
builder.Services.AddRazorPages();
builder.Services.AddHttpClient();

// ✅ Tambahkan worker ke background service
builder.Services.AddHostedService<EmailAdminWorker>();


builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(8);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;

    // Jika kamu kirim cookie lintas-origin (FE beda origin):
    // o.Cookie.SameSite = SameSiteMode.None;
    // o.Cookie.SecurePolicy = CookieSecurePolicy.Always; // butuh HTTPS di FE
});

// JWT
var jwt = builder.Configuration.GetSection("Jwt");
var keyBytes = Encoding.UTF8.GetBytes(jwt["Key"]!);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.RequireHttpsMetadata = false;  // true di production
        o.SaveToken = true;
        o.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHttpClient<FcmService>();

var app = builder.Build();

// ===== HSTS/HTTPS Redirect (aman untuk Azure—App Service sudah di belakang reverse proxy HTTPS) =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// ===== Forwarded Headers (Azure reverse proxy / Front Door / App GW) =====
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedFor
    // optionally set KnownProxies/KnownNetworks if kamu strict
});

// Static files lebih aman sebelum routing
app.UseStaticFiles();

app.UseRouting();

app.UseCors("FlutterDev");
// 🔑 CORS harus di sini
// 🟢 CORS harus di antara UseRouting dan Auth*
app.UseCors("AppCors");

// Swagger (opsional posisi)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SOBAT API v1");
    c.DisplayRequestDuration();
});

// AuthZ
app.UseAuthentication();
app.UseAuthorization();

// Session harus sebelum Map*
app.UseSession();


// Route default (opsional)
app.MapGet("/", () => Results.Redirect("~/Dashboard/Beranda"));

// Endpoint
app.MapControllers();
app.MapRazorPages();

app.Run();
