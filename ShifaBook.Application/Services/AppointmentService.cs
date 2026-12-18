using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Application.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepo;
    private readonly IDoctorRepository _doctorRepo;
    private readonly IScheduleRepository _scheduleRepo;
    private readonly IRepository<Patient> _patientRepo;
    private readonly IRepository<Notification> _notificationRepo;
    private readonly ISlotService _slotService;
    private readonly IAppointmentNotifier _notifier;
    private readonly IReminderQueue _reminderQueue;

    public AppointmentService(
        IAppointmentRepository appointmentRepo,
        IDoctorRepository doctorRepo,
        IScheduleRepository scheduleRepo,
        IRepository<Patient> patientRepo,
        IRepository<Notification> notificationRepo,
        ISlotService slotService,
        IAppointmentNotifier notifier,
        IReminderQueue reminderQueue)
    {
        _appointmentRepo = appointmentRepo;
        _doctorRepo = doctorRepo;
        _scheduleRepo = scheduleRepo;
        _patientRepo = patientRepo;
        _notificationRepo = notificationRepo;
        _slotService = slotService;
        _notifier = notifier;
        _reminderQueue = reminderQueue;
    }

    public async Task<ServiceResult<AppointmentDto>> BookAsync(Guid userId, BookAppointmentRequest request, CancellationToken ct = default)
    {
        var patients = await _patientRepo.FindAsync(p => p.UserId == userId, ct);
        var patient = patients.FirstOrDefault();
        if (patient is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Patient profile not found.", 404);
        }

        var doctor = await _doctorRepo.GetDoctorWithDetailsAsync(request.DoctorId, ct);
        if (doctor is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Doctor not found.", 404);
        }

        var slotStartUtc = request.SlotStart.ToUniversalTime();
        if (slotStartUtc <= DateTimeOffset.UtcNow)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Slot must be in the future.", 400);
        }

        var date = DateOnly.FromDateTime(slotStartUtc.UtcDateTime);
        var time = TimeOnly.FromDateTime(slotStartUtc.UtcDateTime);

        var schedules = await _scheduleRepo.GetForDoctorAndDayAsync(doctor.Id, date.DayOfWeek, ct);
        var matchingSchedule = schedules.FirstOrDefault(s =>
        {
            var step = TimeSpan.FromMinutes(s.SlotMinutes > 0 ? s.SlotMinutes : 30);
            if (time < s.StartTime || time.Add(step) > s.EndTime)
                return false;
            var offsetMinutes = (time - s.StartTime).TotalMinutes;
            return Math.Abs(offsetMinutes % step.TotalMinutes) < 0.001;
        });

        if (matchingSchedule is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Requested time is outside the doctor's schedule.", 400);
        }

        if (await _appointmentRepo.HasActiveAppointmentAtAsync(doctor.Id, slotStartUtc, ct))
        {
            return new ServiceResult<AppointmentDto>(false, null, "Slot just taken", 409);
        }

        var slotMinutes = matchingSchedule.SlotMinutes > 0 ? matchingSchedule.SlotMinutes : 30;
        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patient.Id,
            PatientName = patient.User?.FullName ?? string.Empty,
            DoctorId = doctor.Id,
            DoctorName = doctor.User?.FullName ?? string.Empty,
            SlotStart = slotStartUtc,
            SlotEnd = slotStartUtc.AddMinutes(slotMinutes),
            Status = AppointmentStatus.Pending,
            Reason = request.Reason?.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _appointmentRepo.AddAsync(appointment, ct);

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RecipientName = patient.User?.FullName ?? appointment.PatientName,
            AppointmentId = appointment.Id,
            Message = $"Reminder: Appointment with {doctor.User.FullName} on {slotStartUtc:yyyy-MM-dd HH:mm} UTC.",
            Status = NotificationStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _notificationRepo.AddAsync(notification, ct);

        try
        {
            await _appointmentRepo.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (IsUniqueConstraintViolation(ex))
        {
            return new ServiceResult<AppointmentDto>(false, null, "Slot just taken", 409);
        }

        _slotService.InvalidateSlotsCache(doctor.Id, date);
        await _notifier.NotifySlotBookedAsync(doctor.Id, slotStartUtc, ct);
        await _reminderQueue.EnqueueAsync(notification.Id, ct);

        var loaded = await _appointmentRepo.GetWithDetailsAsync(appointment.Id, ct);
        if (loaded is not null && (string.IsNullOrEmpty(loaded.PatientName) || string.IsNullOrEmpty(loaded.DoctorName)))
        {
            loaded.PatientName = loaded.Patient?.User?.FullName ?? string.Empty;
            loaded.DoctorName = loaded.Doctor?.User?.FullName ?? string.Empty;
            _appointmentRepo.Update(loaded);
            await _appointmentRepo.SaveChangesAsync(ct);
        }
        return new ServiceResult<AppointmentDto>(true, MapAppointment(loaded ?? appointment), null, 201);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetMyAppointmentsAsync(Guid userId, CancellationToken ct = default)
    {
        var patients = await _patientRepo.FindAsync(p => p.UserId == userId, ct);
        var patient = patients.FirstOrDefault();
        if (patient is null)
        {
            return Array.Empty<AppointmentDto>();
        }

        var list = await _appointmentRepo.GetForPatientAsync(patient.Id, ct);
        return list.Select(MapAppointment).ToList();
    }

    public async Task<ServiceResult<AppointmentDto>> CancelAsync(Guid userId, Guid appointmentId, CancellationToken ct = default)
    {
        var patients = await _patientRepo.FindAsync(p => p.UserId == userId, ct);
        var patient = patients.FirstOrDefault();
        if (patient is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Patient profile not found.", 404);
        }

        var appointment = await _appointmentRepo.GetWithDetailsAsync(appointmentId, ct);
        if (appointment is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Appointment not found.", 404);
        }

        if (appointment.PatientId != patient.Id)
        {
            return new ServiceResult<AppointmentDto>(false, null, "You can only cancel your own appointments.", 403);
        }

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Appointment is already cancelled.", 400);
        }

        if (appointment.Status == AppointmentStatus.Completed)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Completed appointments cannot be cancelled.", 400);
        }

        appointment.Status = AppointmentStatus.Cancelled;
        _appointmentRepo.Update(appointment);
        await _appointmentRepo.SaveChangesAsync(ct);

        var date = DateOnly.FromDateTime(appointment.SlotStart.UtcDateTime);
        _slotService.InvalidateSlotsCache(appointment.DoctorId, date);
        await _notifier.NotifySlotFreedAsync(appointment.DoctorId, appointment.SlotStart, ct);

        return new ServiceResult<AppointmentDto>(true, MapAppointment(appointment), null, 200);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetDoctorScheduleAsync(Guid userId, DateOnly date, CancellationToken ct = default)
    {
        var doctors = await _doctorRepo.FindAsync(d => d.UserId == userId, ct);
        var doctor = doctors.FirstOrDefault();
        if (doctor is null)
        {
            return Array.Empty<AppointmentDto>();
        }

        var list = await _appointmentRepo.GetForDoctorOnDateAsync(doctor.Id, date, ct);
        return list.Select(MapAppointment).ToList();
    }

    public async Task<ServiceResult<AppointmentDto>> UpdateStatusAsync(Guid userId, Guid appointmentId, AppointmentStatus newStatus, CancellationToken ct = default)
    {
        if (newStatus is not (AppointmentStatus.Confirmed or AppointmentStatus.Completed or AppointmentStatus.NoShow))
        {
            return new ServiceResult<AppointmentDto>(false, null, "Doctors can only set status to Confirmed, Completed, or NoShow.", 400);
        }

        var doctors = await _doctorRepo.FindAsync(d => d.UserId == userId, ct);
        var doctor = doctors.FirstOrDefault();
        if (doctor is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Doctor profile not found.", 404);
        }

        var appointment = await _appointmentRepo.GetWithDetailsAsync(appointmentId, ct);
        if (appointment is null)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Appointment not found.", 404);
        }

        if (appointment.DoctorId != doctor.Id)
        {
            return new ServiceResult<AppointmentDto>(false, null, "You can only update your own appointments.", 403);
        }

        if (appointment.Status == AppointmentStatus.Cancelled)
        {
            return new ServiceResult<AppointmentDto>(false, null, "Cannot update a cancelled appointment.", 400);
        }

        appointment.Status = newStatus;
        _appointmentRepo.Update(appointment);
        await _appointmentRepo.SaveChangesAsync(ct);

        await _notifier.NotifyStatusChangedAsync(appointment.Id, newStatus.ToString(), ct);
        return new ServiceResult<AppointmentDto>(true, MapAppointment(appointment), null, 200);
    }

    public static AppointmentDto MapAppointment(Appointment a) => new(
        a.Id,
        a.PatientId,
        a.Patient?.User?.FullName ?? string.Empty,
        a.DoctorId,
        a.Doctor?.User?.FullName ?? string.Empty,
        a.Doctor?.Department?.Name ?? string.Empty,
        a.SlotStart,
        a.SlotEnd,
        a.Status,
        a.Reason,
        a.CreatedAt);

    private static bool IsUniqueConstraintViolation(Exception ex)
    {
        var current = ex;
        while (current is not null)
        {
            var msg = current.Message;
            if (msg.Contains("23505", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            current = current.InnerException;
        }
        return false;
    }
}
