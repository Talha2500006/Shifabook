using ShifaBook.Domain.DTOs;

namespace ShifaBook.Shared.UI.Services;

public interface ILocalStore
{
    Task SaveAppointmentsAsync(IReadOnlyList<AppointmentDto> appointments);
    Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync();
}
