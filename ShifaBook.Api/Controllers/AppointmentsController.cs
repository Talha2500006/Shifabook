using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Api.Controllers;

[ApiController]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;
    private readonly AppDbContext _db;

    public AppointmentsController(IAppointmentService appointmentService, AppDbContext db)
    {
        _appointmentService = appointmentService;
        _db = db;
    }

    [HttpPost("api/appointments")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<AppointmentDto>> Book([FromBody] BookAppointmentRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var result = await _appointmentService.BookAsync(userId, request, ct);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.Error });
        }

        return StatusCode(result.StatusCode, result.Data);
    }

    [HttpGet("api/appointments/my")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> GetMy(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        return Ok(await _appointmentService.GetMyAppointmentsAsync(userId, ct));
    }

    [HttpPut("api/appointments/{id:guid}/cancel")]
    [Authorize(Roles = "Patient")]
    public async Task<ActionResult<AppointmentDto>> Cancel(Guid id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var result = await _appointmentService.CancelAsync(userId, id, ct);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.Error });
        }

        return Ok(result.Data);
    }

    [HttpGet("api/doctor/appointments")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> GetDoctorSchedule([FromQuery] DateOnly? date, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return Ok(await _appointmentService.GetDoctorScheduleAsync(userId, targetDate, ct));
    }

    [HttpPut("api/appointments/{id:guid}/status")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<AppointmentDto>> UpdateStatus(Guid id, [FromBody] UpdateAppointmentStatusRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var result = await _appointmentService.UpdateStatusAsync(userId, id, request.Status, ct);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.Error });
        }

        return Ok(result.Data);
    }

    [HttpPost("api/appointments/{id:guid}/notes")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<ConsultationNoteDto>> AddNote(Guid id, [FromBody] ConsultationNoteRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var doctor = await _db.Doctors.FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (doctor is null) return NotFound(new { message = "Doctor profile not found." });

        var appt = await _db.Appointments.Include(a => a.ConsultationNote).FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appt is null) return NotFound(new { message = "Appointment not found." });
        if (appt.DoctorId != doctor.Id) return StatusCode(403, new { message = "Not your appointment." });

        if (appt.ConsultationNote is null)
        {
            appt.ConsultationNote = new ConsultationNote
            {
                Id = Guid.NewGuid(),
                AppointmentId = appt.Id,
                PatientName = appt.PatientName,
                DoctorName = appt.DoctorName,
                Diagnosis = request.Diagnosis.Trim(),
                Notes = request.Notes.Trim(),
                CreatedAt = DateTimeOffset.UtcNow
            };
            _db.ConsultationNotes.Add(appt.ConsultationNote);
        }
        else
        {
            appt.ConsultationNote.Diagnosis = request.Diagnosis.Trim();
            appt.ConsultationNote.Notes = request.Notes.Trim();
        }

        await _db.SaveChangesAsync(ct);
        var n = appt.ConsultationNote;
        return Ok(new ConsultationNoteDto(n.Id, n.AppointmentId, n.Diagnosis, n.Notes, n.CreatedAt));
    }

    [HttpGet("api/appointments/{id:guid}/notes")]
    [Authorize(Roles = "Patient,Doctor,Admin")]
    public async Task<ActionResult<ConsultationNoteDto>> GetNote(Guid id, CancellationToken ct)
    {
        var note = await _db.ConsultationNotes.AsNoTracking().FirstOrDefaultAsync(n => n.AppointmentId == id, ct);
        return note is null
            ? NotFound()
            : Ok(new ConsultationNoteDto(note.Id, note.AppointmentId, note.Diagnosis, note.Notes, note.CreatedAt));
    }

    [HttpGet("api/doctor/schedule")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult<IReadOnlyList<DoctorScheduleItemDto>>> GetMySchedule(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var doctor = await _db.Doctors.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (doctor is null) return NotFound();

        var schedules = await _db.DoctorSchedules.AsNoTracking()
            .Where(s => s.DoctorId == doctor.Id)
            .OrderBy(s => s.DayOfWeek)
            .Select(s => new DoctorScheduleItemDto(s.DayOfWeek, s.StartTime, s.EndTime, s.SlotMinutes))
            .ToListAsync(ct);

        return Ok(schedules);
    }

    [HttpPut("api/doctor/schedule")]
    [Authorize(Roles = "Doctor")]
    public async Task<ActionResult> UpdateMySchedule([FromBody] UpdateDoctorScheduleRequest request, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var doctor = await _db.Doctors.Include(d => d.Schedules).Include(d => d.User).FirstOrDefaultAsync(d => d.UserId == userId, ct);
        if (doctor is null) return NotFound();

        _db.DoctorSchedules.RemoveRange(doctor.Schedules);
        foreach (var item in request.Schedules)
        {
            if (item.EndTime <= item.StartTime)
                return BadRequest(new { message = $"EndTime must be after StartTime for {item.DayOfWeek}." });

            _db.DoctorSchedules.Add(new DoctorSchedule
            {
                Id = Guid.NewGuid(),
                DoctorId = doctor.Id,
                DoctorName = doctor.User?.FullName ?? doctor.FullName,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                SlotMinutes = item.SlotMinutes > 0 ? item.SlotMinutes : 30
            });
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { message = "Schedule updated." });
    }

    private Guid GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
    }
}
