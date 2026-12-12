using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Application.Interfaces;

public interface IDoctorService
{
    Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<DoctorDto>> GetDoctorsAsync(Guid? departmentId, CancellationToken ct = default);
    Task<DoctorDto?> GetDoctorAsync(Guid doctorId, CancellationToken ct = default);
}

public interface ISlotService
{
    Task<IReadOnlyList<SlotDto>> GetAvailableSlotsAsync(Guid doctorId, DateOnly date, CancellationToken ct = default);
    void InvalidateSlotsCache(Guid doctorId, DateOnly date);
}

public record ServiceResult<T>(bool Succeeded, T? Data, string? Error, int StatusCode = 200);

public interface IAppointmentService
{
    Task<ServiceResult<AppointmentDto>> BookAsync(Guid userId, BookAppointmentRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> GetMyAppointmentsAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<AppointmentDto>> CancelAsync(Guid userId, Guid appointmentId, CancellationToken ct = default);
    Task<IReadOnlyList<AppointmentDto>> GetDoctorScheduleAsync(Guid userId, DateOnly date, CancellationToken ct = default);
    Task<ServiceResult<AppointmentDto>> UpdateStatusAsync(Guid userId, Guid appointmentId, AppointmentStatus newStatus, CancellationToken ct = default);
}
