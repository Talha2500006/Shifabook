using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ShifaBook.Api.Hubs;
using ShifaBook.Api.Workers;
using ShifaBook.Infrastructure.AI;
using ShifaBook.Application.Interfaces;
using ShifaBook.Application.Services;
using ShifaBook.Domain.Entities;
using ShifaBook.Infrastructure.Auth;
using ShifaBook.Infrastructure.Caching;
using ShifaBook.Infrastructure.Data;
using ShifaBook.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Database (PostgreSQL on Supabase via ConnectionStrings__Default)
var connectionString = builder.Configuration.GetConnectionString("Default");
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
    {
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            options.UseNpgsql(connectionString);
        }
    });
}

// ASP.NET Core Identity
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 6;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, config) =>
    {
        var key = config["Jwt:Key"] ?? string.Empty;
        var issuer = config["Jwt:Issuer"] ?? "ShifaBook";
        var audience = config["Jwt:Audience"] ?? "ShifaBook.Clients";

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = string.IsNullOrWhiteSpace(key)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/appointments"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// CORS for Blazor WebAssembly PWA
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5000", "https://localhost:5001", "http://localhost:5173", "https://localhost:7173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("PwaCors", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICacheService, CacheService>();

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
builder.Services.AddScoped<IScheduleRepository, ScheduleRepository>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IKnowledgeRepository, KnowledgeRepository>();

builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<ISlotService, SlotService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<ISymptomGuideService, SymptomGuideService>();

builder.Services.AddSignalR();
builder.Services.AddSingleton<IAppointmentNotifier, SignalRAppointmentNotifier>();
builder.Services.AddSingleton<ReminderQueue>();
builder.Services.AddSingleton<IReminderQueue>(sp => sp.GetRequiredService<ReminderQueue>());
builder.Services.AddHostedService<ReminderWorker>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseCors("PwaCors");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<AppointmentHub>("/hubs/appointments");
app.MapHealthChecks("/health");

// Seed database on --seed flag or in Development (when a connection string is configured)
var shouldSeed = args.Contains("--seed", StringComparer.OrdinalIgnoreCase);
if (shouldSeed || (app.Environment.IsDevelopment() && !string.IsNullOrWhiteSpace(connectionString)))
{
    await DbSeeder.SeedAsync(app.Services);
    if (shouldSeed)
    {
        return;
    }
}

app.Run();

public partial class Program { }
