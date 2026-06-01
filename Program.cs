using HsrpFetcher.Data;
using HsrpFetcher.Services;
using HsrpFetcher.Workers;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ─── Windows Service Support ──────────────────────────────────────────────────
builder.Host.UseWindowsService(options =>
{
    options.ServiceName = "HSRP Daily Fetcher";
});

// ─── Database ─────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ─── HTTP Client ──────────────────────────────────────────────────────────────
builder.Services.AddHttpClient<IHsrpApiService, HsrpApiService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(60);
});

// ─── Application Services ─────────────────────────────────────────────────────
builder.Services.AddScoped<IHsrpSyncService, HsrpSyncService>();
builder.Services.AddScoped<IHsrpApiService, HsrpApiService>();

// ─── Background Worker ────────────────────────────────────────────────────────
builder.Services.AddHostedService<DailyFetchWorker>();

// ─── API / Swagger ────────────────────────────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
    });
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "HSRP Fetcher API", Version = "v1" });
});

var app = builder.Build();

// ─── Auto-migrate DB on startup ───────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ─── Middleware ───────────────────────────────────────────────────────────────
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "HSRP Fetcher API v1");
    c.RoutePrefix = string.Empty; // Swagger at root "/"
});

app.MapControllers();

app.Run();
