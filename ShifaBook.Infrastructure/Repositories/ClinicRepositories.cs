using Microsoft.EntityFrameworkCore;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Infrastructure.Repositories;

public class DoctorRepository : Repository<Doctor>, IDoctorRepository
{
    public DoctorRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Doctor>> GetDoctorsWithDetailsAsync(Guid? departmentId, CancellationToken ct = default)
    {
        var query = Db.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Department)
            .AsQueryable();

        if (departmentId.HasValue)
        {
            query = query.Where(d => d.DepartmentId == departmentId.Value);
        }

        return await query.OrderBy(d => d.User.FullName).ToListAsync(ct);
    }

    public async Task<Doctor?> GetDoctorWithDetailsAsync(Guid doctorId, CancellationToken ct = default)
        => await Db.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Include(d => d.Department)
            .FirstOrDefaultAsync(d => d.Id == doctorId, ct);
}

public class ScheduleRepository : Repository<DoctorSchedule>, IScheduleRepository
{
    public ScheduleRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<DoctorSchedule>> GetForDoctorAndDayAsync(Guid doctorId, DayOfWeek dayOfWeek, CancellationToken ct = default)
        => await Db.DoctorSchedules
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId && s.DayOfWeek == dayOfWeek)
            .ToListAsync(ct);
}

public class AppointmentRepository : Repository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<Appointment>> GetForDoctorOnDateAsync(Guid doctorId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var dayEnd = dayStart.AddDays(1);

        return await Db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Department)
            .Where(a => a.DoctorId == doctorId && a.SlotStart >= dayStart && a.SlotStart < dayEnd)
            .OrderBy(a => a.SlotStart)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Appointment>> GetForPatientAsync(Guid patientId, CancellationToken ct = default)
        => await Db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Department)
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.SlotStart)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Appointment>> GetFilteredAsync(DateOnly? date, Guid? doctorId, AppointmentStatus? status, CancellationToken ct = default)
    {
        var query = Db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Department)
            .AsQueryable();

        if (date.HasValue)
        {
            var dayStart = new DateTimeOffset(date.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(a => a.SlotStart >= dayStart && a.SlotStart < dayEnd);
        }

        if (doctorId.HasValue)
        {
            query = query.Where(a => a.DoctorId == doctorId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        return await query.OrderByDescending(a => a.SlotStart).ToListAsync(ct);
    }

    public async Task<Appointment?> GetWithDetailsAsync(Guid appointmentId, CancellationToken ct = default)
        => await Db.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Include(a => a.Doctor).ThenInclude(d => d.Department)
            .FirstOrDefaultAsync(a => a.Id == appointmentId, ct);

    public async Task<bool> HasActiveAppointmentAtAsync(Guid doctorId, DateTimeOffset slotStart, CancellationToken ct = default)
        => await Db.Appointments
            .AsNoTracking()
            .AnyAsync(a => a.DoctorId == doctorId && a.SlotStart == slotStart && a.Status != AppointmentStatus.Cancelled, ct);
}

public class KnowledgeRepository : Repository<KnowledgeDocument>, IKnowledgeRepository
{
    public KnowledgeRepository(AppDbContext db) : base(db) { }

    public async Task<IReadOnlyList<KnowledgeDocument>> GetAllWithDepartmentAsync(CancellationToken ct = default)
        => await Db.KnowledgeDocuments
            .AsNoTracking()
            .Include(k => k.Department)
            .ToListAsync(ct);
}
