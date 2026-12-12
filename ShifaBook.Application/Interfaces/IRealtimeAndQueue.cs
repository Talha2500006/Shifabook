namespace ShifaBook.Application.Interfaces;

public interface IAppointmentNotifier
{
    Task NotifySlotBookedAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default);
    Task NotifySlotFreedAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default);
    Task NotifyStatusChangedAsync(Guid appointmentId, string newStatus, CancellationToken ct = default);
}

public interface IReminderQueue
{
    ValueTask EnqueueAsync(Guid notificationId, CancellationToken ct = default);
}
