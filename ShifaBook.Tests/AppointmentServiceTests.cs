using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using ShifaBook.Api.Services;
using ShifaBook.Application.Services;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Caching;
using ShifaBook.Infrastructure.Data;
using ShifaBook.Infrastructure.Repositories;

namespace ShifaBook.Tests;

public class AppointmentServiceTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;
    private AppointmentService _sut = null!;
    private SlotService _slotService = null!;
    private Guid _patient1UserId;
    private Guid _patient2UserId;
    private Guid _doctorUserId;
    private Guid _otherDoctorUserId;
    private Guid _doctorId;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        await _connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _db = new AppDbContext(options);
        await _db.Database.EnsureCreatedAsync();

        var dept = new Department { Id = Guid.NewGuid(), Name = "Cardiology", Description = "Heart" };
        _db.Departments.Add(dept);

        _patient1UserId = Guid.NewGuid();
        _patient2UserId = Guid.NewGuid();
        _doctorUserId = Guid.NewGuid();
        _otherDoctorUserId = Guid.NewGuid();

        _db.Users.AddRange(
            new ApplicationUser { Id = _patient1UserId, UserName = "p1@test", Email = "p1@test", FullName = "Patient One", Role = UserRole.Patient },
            new ApplicationUser { Id = _patient2UserId, UserName = "p2@test", Email = "p2@test", FullName = "Patient Two", Role = UserRole.Patient },
            new ApplicationUser { Id = _doctorUserId, UserName = "d1@test", Email = "d1@test", FullName = "Doctor One", Role = UserRole.Doctor },
            new ApplicationUser { Id = _otherDoctorUserId, UserName = "d2@test", Email = "d2@test", FullName = "Doctor Two", Role = UserRole.Doctor }
        );

        _db.Patients.AddRange(
            new Patient { Id = Guid.NewGuid(), UserId = _patient1UserId },
            new Patient { Id = Guid.NewGuid(), UserId = _patient2UserId }
        );

        _doctorId = Guid.NewGuid();
        _db.Doctors.AddRange(
            new Doctor { Id = _doctorId, UserId = _doctorUserId, DepartmentId = dept.Id, Qualification = "MD", ExperienceYears = 5, ConsultationFee = 1000 },
            new Doctor { Id = Guid.NewGuid(), UserId = _otherDoctorUserId, DepartmentId = dept.Id, Qualification = "MD", ExperienceYears = 3, ConsultationFee = 1000 }
        );

        _db.DoctorSchedules.Add(new DoctorSchedule
        {
            Id = Guid.NewGuid(),
            DoctorId = _doctorId,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0),
            SlotMinutes = 30
        });

        await _db.SaveChangesAsync();

        var cache = new CacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<CacheService>.Instance);
        var apptRepo = new AppointmentRepository(_db);
        var docRepo = new DoctorRepository(_db);
        var schedRepo = new ScheduleRepository(_db);
        _slotService = new SlotService(schedRepo, apptRepo, cache);

        _sut = new AppointmentService(
            apptRepo,
            docRepo,
            schedRepo,
            new Repository<Patient>(_db),
            new Repository<Notification>(_db),
            _slotService,
            new NoOpAppointmentNotifier(),
            new NoOpReminderQueue());
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static DateOnly NextMonday()
    {
        var d = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1);
        return d;
    }

    [Fact]
    public async Task Book_RejectsDoubleBooking_CancelFreesSlot_StatusRulesEnforced()
    {
        var monday = NextMonday();
        var slot = new DateTimeOffset(monday.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero);

        // Book succeeds
        var book1 = await _sut.BookAsync(_patient1UserId, new BookAppointmentRequest(_doctorId, slot, "Checkup"));
        Assert.True(book1.Succeeded);
        Assert.Equal(AppointmentStatus.Pending, book1.Data!.Status);

        // Second booking on same slot -> 409 Conflict
        var book2 = await _sut.BookAsync(_patient2UserId, new BookAppointmentRequest(_doctorId, slot, "Urgent"));
        Assert.False(book2.Succeeded);
        Assert.Equal(409, book2.StatusCode);
        Assert.Equal("Slot just taken", book2.Error);

        // Another patient cannot cancel patient1's appointment
        var badCancel = await _sut.CancelAsync(_patient2UserId, book1.Data.Id);
        Assert.False(badCancel.Succeeded);
        Assert.Equal(403, badCancel.StatusCode);

        // Other doctor cannot update status
        var badDoc = await _sut.UpdateStatusAsync(_otherDoctorUserId, book1.Data.Id, AppointmentStatus.Confirmed);
        Assert.False(badDoc.Succeeded);
        Assert.Equal(403, badDoc.StatusCode);

        // Doctor can confirm, cannot set Pending
        var invalidStatus = await _sut.UpdateStatusAsync(_doctorUserId, book1.Data.Id, AppointmentStatus.Pending);
        Assert.False(invalidStatus.Succeeded);
        Assert.Equal(400, invalidStatus.StatusCode);

        var confirm = await _sut.UpdateStatusAsync(_doctorUserId, book1.Data.Id, AppointmentStatus.Confirmed);
        Assert.True(confirm.Succeeded);
        Assert.Equal(AppointmentStatus.Confirmed, confirm.Data!.Status);

        // Cancel frees the slot
        var cancel = await _sut.CancelAsync(_patient1UserId, book1.Data.Id);
        Assert.True(cancel.Succeeded);
        Assert.Equal(AppointmentStatus.Cancelled, cancel.Data!.Status);

        // Slot is free again
        var slotsAfter = await _slotService.GetAvailableSlotsAsync(_doctorId, monday);
        Assert.Contains(slotsAfter, s => s.SlotStart == slot);

        // Patient 2 can now book it
        var rebook = await _sut.BookAsync(_patient2UserId, new BookAppointmentRequest(_doctorId, slot, "Rebooked"));
        Assert.True(rebook.Succeeded);
    }
}
