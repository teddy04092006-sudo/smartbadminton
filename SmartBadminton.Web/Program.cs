using Microsoft.EntityFrameworkCore;
using SmartBadminton.Application.Interfaces;
using SmartBadminton.Application.Services;
using SmartBadminton.Infrastructure.Data;
using SmartBadminton.Infrastructure.Repositories;
using SmartBadminton.Web.Hubs;
using SmartBadminton.Web.Middleware;
using SmartBadminton.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=(localdb)\\mssqllocaldb;Database=SmartBadmintonDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Repositories & UnitOfWork
builder.Services.AddScoped<ICourtRepository, CourtRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IMatchParticipantRepository, MatchParticipantRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Application Services
builder.Services.AddScoped<ICourtService, CourtService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IMatchmakingService, MatchmakingService>();
builder.Services.AddScoped<IBillingService, BillingService>();

// Real-time SignalR
builder.Services.AddSignalR();
builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

// MVC + API + Swagger
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Smart Badminton Court & Matchmaking API", Version = "v1" });
});

var app = builder.Build();

// Auto-migrate & Seed Data with retry (for Docker SQL Server cold start)
await InitializeDatabaseAsync(app.Services, app.Logger);

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllers();
app.MapHub<CourtHub>("/hubs/court");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

static async Task InitializeDatabaseAsync(IServiceProvider services, ILogger logger)
{
    const int maxRetries = 10;
    for (var attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();
            await DbSeeder.SeedAsync(context);
            logger.LogInformation("Database migrated and seeded successfully.");
            return;
        }
        catch (Exception ex) when (attempt < maxRetries)
        {
            logger.LogWarning(ex, "Database not ready yet (attempt {Attempt}/{Max}). Retrying in 3s...", attempt, maxRetries);
            await Task.Delay(3000);
        }
    }
}
