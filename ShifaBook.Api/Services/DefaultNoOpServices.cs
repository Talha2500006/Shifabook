using ShifaBook.Application.Interfaces;

namespace ShifaBook.Api.Services;

public class NoOpAppointmentNotifier : IAppointmentNotifier
{
    public Task NotifySlotBookedAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default) => Task.CompletedTask;
    public Task NotifySlotFreedAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default) => Task.CompletedTask;
    public Task NotifyStatusChangedAsync(Guid appointmentId, string newStatus, CancellationToken ct = default) => Task.CompletedTask;
}

public class NoOpReminderQueue : IReminderQueue
{
    public ValueTask EnqueueAsync(Guid notificationId, CancellationToken ct = default) => ValueTask.CompletedTask;
}
