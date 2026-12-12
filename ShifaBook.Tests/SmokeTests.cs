using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShifaBook.Domain.DTOs;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Tests;

public class SmokeTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "test-super-secret-jwt-key-minimum-32-characters!",
                    ["Jwt:Issuer"] = "ShifaBook",
                    ["Jwt:Audience"] = "ShifaBook.Clients"
                });
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            });
        });

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(scope.ServiceProvider);

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RegisterAndLogin_ReturnsValidJwtWithRoleClaim()
    {
        var registerReq = new RegisterRequest(
            "newpatient@shifabook.test",
            "Pass123!",
            "New Patient",
            "+92-300-9999999",
            new DateOnly(2000, 1, 1),
            "Male");

        var regResponse = await _client.PostAsJsonAsync("/api/auth/register", registerReq);
        Assert.Equal(HttpStatusCode.OK, regResponse.StatusCode);

        var regBody = await regResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(regBody);
        Assert.Equal("Patient", regBody.Role);
        Assert.False(string.IsNullOrWhiteSpace(regBody.Token));

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(regBody.Token);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Patient");

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("patient1@shifabook.test", DbSeeder.DemoPassword));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var loginBody = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(loginBody);
        Assert.Equal("Patient", loginBody.Role);
    }
}
