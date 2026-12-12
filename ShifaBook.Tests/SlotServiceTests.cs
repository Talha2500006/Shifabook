using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using ShifaBook.Application.Interfaces;
using ShifaBook.Application.Services;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Caching;

namespace ShifaBook.Tests;

public class SlotServiceTests
{
    private static DateOnly NextMonday()
    {
        var d = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        while (d.DayOfWeek != DayOfWeek.Monday) d = d.AddDays(1);
        return d;
    }

    [Fact]
    public async Task GetAvailableSlots_GeneratesSlots_RemovesBooked_IgnoresCancelled()
    {
        var doctorId = Guid.NewGuid();
        var monday = NextMonday();

        var schedules = new List<DoctorSchedule>
        {
            new()
            {
                Id = Guid.NewGuid(),
                DoctorId = doctorId,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(11, 0),
                SlotMinutes = 30
            }
        };

        var slot0900 = new DateTimeOffset(monday.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero);
        var slot0930 = new DateTimeOffset(monday.ToDateTime(new TimeOnly(9, 30)), TimeSpan.Zero);

        var appointments = new List<Appointment>
        {
            new() { Id = Guid.NewGuid(), DoctorId = doctorId, SlotStart = slot0900, SlotEnd = slot0900.AddMinutes(30), Status = AppointmentStatus.Confirmed },
            new() { Id = Guid.NewGuid(), DoctorId = doctorId, SlotStart = slot0930, SlotEnd = slot0930.AddMinutes(30), Status = AppointmentStatus.Cancelled }
        };

        var cache = new CacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<CacheService>.Instance);
        var sut = new SlotService(
            new FakeScheduleRepo(schedules),
            new FakeAppointmentRepo(appointments),
            cache);

        var slots = await sut.GetAvailableSlotsAsync(doctorId, monday);

        Assert.Equal(3, slots.Count); // 09:30 (cancelled), 10:00, 10:30
        Assert.DoesNotContain(slots, s => s.SlotStart == slot0900);
        Assert.Contains(slots, s => s.SlotStart == slot0930);
    }

    private class FakeScheduleRepo(IReadOnlyList<DoctorSchedule> items) : IScheduleRepository
    {
        public Task<IReadOnlyList<DoctorSchedule>> GetForDoctorAndDayAsync(Guid doctorId, DayOfWeek dayOfWeek, CancellationToken ct = default)
            => Task.FromResult((IReadOnlyList<DoctorSchedule>)items.Where(s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek).ToList());
        public Task<DoctorSchedule?> GetByIdAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<DoctorSchedule>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<DoctorSchedule>> FindAsync(System.Linq.Expressions.Expression<Func<DoctorSchedule, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddAsync(DoctorSchedule entity, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(DoctorSchedule entity) => throw new NotImplementedException();
        public void Remove(DoctorSchedule entity) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private class FakeAppointmentRepo(IReadOnlyList<Appointment> items) : IAppointmentRepository
    {
        public Task<IReadOnlyList<Appointment>> GetForDoctorOnDateAsync(Guid doctorId, DateOnly date, CancellationToken ct = default)
            => Task.FromResult((IReadOnlyList<Appointment>)items.Where(a => a.DoctorId == doctorId).ToList());
        public Task<IReadOnlyList<Appointment>> GetForPatientAsync(Guid patientId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Appointment>> GetFilteredAsync(DateOnly? date, Guid? doctorId, AppointmentStatus? status, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Appointment?> GetWithDetailsAsync(Guid appointmentId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> HasActiveAppointmentAtAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Appointment?> GetByIdAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Appointment>> GetAllAsync(CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<Appointment>> FindAsync(System.Linq.Expressions.Expression<Func<Appointment, bool>> predicate, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AddAsync(Appointment entity, CancellationToken ct = default) => throw new NotImplementedException();
        public void Update(Appointment entity) => throw new NotImplementedException();
        public void Remove(Appointment entity) => throw new NotImplementedException();
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
