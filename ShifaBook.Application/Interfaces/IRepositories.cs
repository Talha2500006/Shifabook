using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Application.Interfaces;

public interface IDoctorRepository : IRepository<Doctor>
{
    Task<IReadOnlyList<Doctor>> GetDoctorsWithDetailsAsync(Guid? departmentId, CancellationToken ct = default);
    Task<Doctor?> GetDoctorWithDetailsAsync(Guid doctorId, CancellationToken ct = default);
}

public interface IScheduleRepository : IRepository<DoctorSchedule>
{
    Task<IReadOnlyList<DoctorSchedule>> GetForDoctorAndDayAsync(Guid doctorId, DayOfWeek dayOfWeek, CancellationToken ct = default);
}

public interface IAppointmentRepository : IRepository<Appointment>
{
    Task<IReadOnlyList<Appointment>> GetForDoctorOnDateAsync(Guid doctorId, DateOnly date, CancellationToken ct = default);
    Task<IReadOnlyList<Appointment>> GetForPatientAsync(Guid patientId, CancellationToken ct = default);
    Task<IReadOnlyList<Appointment>> GetFilteredAsync(DateOnly? date, Guid? doctorId, AppointmentStatus? status, CancellationToken ct = default);
    Task<Appointment?> GetWithDetailsAsync(Guid appointmentId, CancellationToken ct = default);
    Task<bool> HasActiveAppointmentAtAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default);
}

public interface IKnowledgeRepository : IRepository<KnowledgeDocument>
{
    Task<IReadOnlyList<KnowledgeDocument>> GetAllWithDepartmentAsync(CancellationToken ct = default);
}
