using System.Text;
using System.Text.Json;
using Alumni.API.Common;
using Alumni.API.Middlewares;
using Alumni.Application.Interfaces;
using Alumni.Infrastructure;
using Alumni.Persistence;
using Alumni.Persistence.Data;
using Alumni.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

// Yerel geliştirmede (dotnet run) kök dizindeki .env dosyasını yükle
DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);

// Bulut ortamı (Render vb.) PORT ortam değişkenini dinle (0.0.0.0:$PORT)
var portEnv = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(portEnv))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{portEnv}");
}

// Render / Reverse Proxy arkasında gerçek şema (https) ve istemci IP bilgisini koru
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Add services to the container.

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

// JWT Kimlik Doğrulama (Header: Authorization: Bearer <token> + Tarayıcı: HttpOnly Cookie)
var jwtSecret = JwtTokenService.ResolveSecretKey(builder.Configuration);
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AlumniTrackingSystem";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "AlumniTrackingSystemUsers";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ClockSkew = TimeSpan.Zero,
            NameClaimType = "name",
            RoleClaimType = "role"
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                // 1. Öncelik: Authorization: Bearer <token> başlığı (Postman / API istemcileri)
                var authHeader = context.Request.Headers.Authorization.ToString();
                if (!string.IsNullOrWhiteSpace(authHeader) &&
                    authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return Task.CompletedTask;
                }

                // 2. Tarayıcı oturumu: HttpOnly cookie üzerinden JWT okuma
                if (context.Request.Cookies.TryGetValue(JwtTokenService.AuthCookieName, out var cookieToken) &&
                    !string.IsNullOrWhiteSpace(cookieToken))
                {
                    context.Token = cookieToken;
                }

                return Task.CompletedTask;
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "login required" }));
                    return;
                }

                var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
                context.Response.Redirect($"/login?returnUrl={returnUrl}");
            },
            OnForbidden = async context =>
            {
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "not allowed" }));
                }
            }
        };
    });

builder.Services.AddAuthorization();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// Reverse Proxy başlıklarını (X-Forwarded-Proto / For) boru hattının başında çözümle
app.UseForwardedHeaders();

// Global Request Logger Middleware (Terminale formatlı log çıktısı)
app.UseRequestLogging();

// 5xx Guardian Middleware (500 ve 5xx sunucu hatalarını gerekçesiyle/reason ile döndürür)
app.Use5xxGuardian();

// 404 Guardian Middleware (404 hatalarını gerekçesiyle/reason ile döndürür)
app.UseNotFoundGuardian();

// The Bouncer Middleware (Yetkisiz veri değiştirme isteklerini kapıdan çevirir)
app.UseBouncer();

// Configure the HTTP request pipeline.
// OpenAPI & Scalar dokümantasyonu canlı demo ve testler için erişilebilir
app.MapOpenApi();
app.MapScalarApiReference("/api/swagger");

// Konteyner dışı yerel geliştirmede HTTPS yönlendirmesi; Render/Docker içinde TLS reverse proxy'de sonlanır
if (app.Environment.IsDevelopment() &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER")))
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();

// 9. Hafta Merkezi Auth Middleware (Who May Do What RBAC & Sahiplik Kontrolü — Validasyondan Önce)
app.UseAuthMiddleware();

app.UseAuthorization();

// Root route: GET / returns HTML landing page
app.MapGet("/", (HttpContext ctx) => Results.Content(StaticHtmlPages.GetHomePageHtml(ctx.User), "text/html")).WithTags("General");

// Hello route: GET /hello returns "Hello,World!"
app.MapGet("/hello", () => "Hello,World!").WithTags("Test");

// Dynamic hello route: GET /hello/{name} returns "Hello,{name}!"
app.MapGet("/hello/{name}", (string name) => $"Hello,{name}!").WithTags("Test");

// Sum route: GET /sum/{number1:double}/{number2:double} returns sum
app.MapGet("/sum/{number1:double}/{number2:double}", (double number1, double number2) =>
{
    double sum = number1 + number2;
    return sum;
}).WithTags("Test");

// About route: GET /about returns HTML about page
app.MapGet("/about", (HttpContext ctx) => Results.Content(StaticHtmlPages.GetAboutPageHtml(ctx.User), "text/html")).WithTags("General");

// 404 Route: GET /404 returns generic 404 HTML page (define generic 404 page)
app.MapGet("/404", (string? path, string? reason) => 
    Results.Content(StaticHtmlPages.GetNotFoundPageHtml(path, reason), "text/html", statusCode: StatusCodes.Status404NotFound))
    .WithTags("General");

// Health route: GET /api/health returns API & Database health status
app.MapGet("/api/health", async (AlumniDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    if (!canConnect)
    {
        return Results.Json(new
        {
            status = "Unhealthy",
            database = "Disconnected",
            timestamp = DateTime.UtcNow,
            service = "Alumni Tracking System API"
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    return Results.Ok(new
    {
        status = "Healthy",
        database = "Connected",
        timestamp = DateTime.UtcNow,
        service = "Alumni Tracking System API"
    });
}).WithTags("Health");

// Test 500 route: GET /api/test-500 (5xx Guardian Middleware test rotası)
app.MapGet("/api/test-500", () =>
{
    throw new InvalidOperationException("5xx Guardian Testi: Sunucu tarafında beklenmeyen bir hata simüle edildi.");
}).WithTags("Test");



app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// -----------------------------------------------------------------------------
// Otomatik Veritabanı Migration ve Tohumlama (Seed Data)
// Bulut/CI başlangıcında PostgreSQL hazır olana kadar kısa tekrar denemesi yapar
// -----------------------------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var context = services.GetRequiredService<AlumniDbContext>();
    var adminEmail = app.Configuration["ADMIN_EMAIL"];
    var adminPassword = app.Configuration["ADMIN_PASSWORD"];

    const int maxAttempts = 5;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            logger.LogInformation("Veritabanı tabloları kontrol ediliyor ve migration uygulanıyor (Deneme {Attempt}/{Max})...", attempt, maxAttempts);
            await context.Database.MigrateAsync();

            logger.LogInformation("Veritabanı migration ve tohumlama (Seed) kontrolleri yapılıyor...");
            await DatabaseSeeder.SeedAsync(context, logger, adminEmail, adminPassword);
            break;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            logger.LogWarning(ex, "Veritabanı henüz hazır değil (Deneme {Attempt}/{Max}). 2 saniye sonra tekrar denenecek...", attempt, maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Veritabanı migration veya tohumlama (seed) işlemi başarısız oldu.");
            throw;
        }
    }
}

app.Run();

