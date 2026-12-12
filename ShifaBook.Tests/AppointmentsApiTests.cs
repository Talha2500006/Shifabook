using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Tests;

public class AppointmentsApiTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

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

    private static DateOnly NextMonday()
    {
        var d = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1);
        return d;
    }

    [Fact]
    public async Task Login_GetSlots_Book_DoubleBookReturns409_CancelFreesSlot()
    {
        // 1. Login as patient1
        var loginResp = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("patient1@shifabook.test", DbSeeder.DemoPassword));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var auth = await loginResp.Content.ReadFromJsonAsync<AuthResponse>(JsonOpts);
        Assert.NotNull(auth);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        // 2. Get doctors and slots
        var doctors = await _client.GetFromJsonAsync<List<DoctorDto>>("/api/doctors", JsonOpts);
        Assert.NotNull(doctors);
        Assert.NotEmpty(doctors);
        var doctor = doctors[0];

        var date = NextMonday();
        var slots = await _client.GetFromJsonAsync<List<SlotDto>>($"/api/doctors/{doctor.Id}/slots?date={date:yyyy-MM-dd}", JsonOpts);
        Assert.NotNull(slots);
        Assert.NotEmpty(slots);
        var targetSlot = slots[0];

        // 3. Book slot -> 201 Created
        var bookResp = await _client.PostAsJsonAsync("/api/appointments",
            new BookAppointmentRequest(doctor.Id, targetSlot.SlotStart, "Routine checkup"), JsonOpts);
        Assert.Equal(HttpStatusCode.Created, bookResp.StatusCode);
        var booked = await bookResp.Content.ReadFromJsonAsync<AppointmentDto>(JsonOpts);
        Assert.NotNull(booked);
        Assert.Equal(AppointmentStatus.Pending, booked.Status);

        // 4. Book the exact same slot again -> 409 Conflict ("Slot just taken")
        var conflictResp = await _client.PostAsJsonAsync("/api/appointments",
            new BookAppointmentRequest(doctor.Id, targetSlot.SlotStart, "Second try"), JsonOpts);
        Assert.Equal(HttpStatusCode.Conflict, conflictResp.StatusCode);
        var conflictBody = await conflictResp.Content.ReadAsStringAsync();
        Assert.Contains("Slot just taken", conflictBody);

        // 5. Cancel -> 200 OK
        var cancelResp = await _client.PutAsync($"/api/appointments/{booked.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResp.StatusCode);
        var cancelled = await cancelResp.Content.ReadFromJsonAsync<AppointmentDto>(JsonOpts);
        Assert.NotNull(cancelled);
        Assert.Equal(AppointmentStatus.Cancelled, cancelled.Status);
    }
}
