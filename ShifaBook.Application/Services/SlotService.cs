using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Application.Services;

public class SlotService : ISlotService
{
    private readonly IScheduleRepository _scheduleRepo;
    private readonly IAppointmentRepository _appointmentRepo;
    private readonly ICacheService _cache;

    public SlotService(
        IScheduleRepository scheduleRepo,
        IAppointmentRepository appointmentRepo,
        ICacheService cache)
    {
        _scheduleRepo = scheduleRepo;
        _appointmentRepo = appointmentRepo;
        _cache = cache;
    }

    public static string CacheKey(Guid doctorId, DateOnly date) => $"slots:{doctorId}:{date:yyyy-MM-dd}";

    public async Task<IReadOnlyList<SlotDto>> GetAvailableSlotsAsync(Guid doctorId, DateOnly date, CancellationToken ct = default)
    {
        var key = CacheKey(doctorId, date);
        return await _cache.GetOrCreateAsync(key, async () =>
        {
            var schedules = await _scheduleRepo.GetForDoctorAndDayAsync(doctorId, date.DayOfWeek, ct);
            if (schedules.Count == 0)
            {
                return (IReadOnlyList<SlotDto>)Array.Empty<SlotDto>();
            }

            var existing = await _appointmentRepo.GetForDoctorOnDateAsync(doctorId, date, ct);
            var takenStarts = existing
                .Where(a => a.Status != AppointmentStatus.Cancelled)
                .Select(a => a.SlotStart.UtcDateTime)
                .ToHashSet();

            var now = DateTimeOffset.UtcNow;
            var slots = new List<SlotDto>();

            foreach (var schedule in schedules.OrderBy(s => s.StartTime))
            {
                var step = TimeSpan.FromMinutes(schedule.SlotMinutes > 0 ? schedule.SlotMinutes : 30);
                var current = schedule.StartTime;
                while (current.Add(step) <= schedule.EndTime)
                {
                    var slotStart = new DateTimeOffset(date.ToDateTime(current), TimeSpan.Zero);
                    var slotEnd = slotStart.Add(step);

                    if (slotStart > now && !takenStarts.Contains(slotStart.UtcDateTime))
                    {
                        slots.Add(new SlotDto(slotStart, slotEnd, true));
                    }

                    current = current.Add(step);
                }
            }

            return (IReadOnlyList<SlotDto>)slots;
        }, TimeSpan.FromSeconds(60));
    }

    public void InvalidateSlotsCache(Guid doctorId, DateOnly date)
    {
        _cache.Remove(CacheKey(doctorId, date));
    }
}
