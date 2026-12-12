using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ShifaBook.Application.Interfaces;

namespace ShifaBook.Api.Hubs;

[Authorize]
public class AppointmentHub : Hub
{
}

public class SignalRAppointmentNotifier : IAppointmentNotifier
{
    private readonly IHubContext<AppointmentHub> _hub;

    public SignalRAppointmentNotifier(IHubContext<AppointmentHub> hub)
    {
        _hub = hub;
    }

    public Task NotifySlotBookedAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("SlotBooked", doctorId, slotStart, ct);

    public Task NotifySlotFreedAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("SlotFreed", doctorId, slotStart, ct);

    public Task NotifyStatusChangedAsync(Guid appointmentId, string newStatus, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("AppointmentStatusChanged", appointmentId, newStatus, ct);
}
