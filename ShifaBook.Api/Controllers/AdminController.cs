using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShifaBook.Application.Interfaces;
using ShifaBook.Application.Services;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAppointmentRepository _appointmentRepo;
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICacheService _cache;

    public AdminController(
        IAppointmentRepository appointmentRepo,
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        ICacheService cache)
    {
        _appointmentRepo = appointmentRepo;
        _db = db;
        _userManager = userManager;
        _cache = cache;
    }

    [HttpGet("dashboard/summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken ct)
    {
        var all = await _appointmentRepo.GetAllAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var todayCount = all.Count(a => DateOnly.FromDateTime(a.SlotStart.UtcDateTime) == today);
        var pending = all.Count(a => a.Status == AppointmentStatus.Pending);
        var confirmed = all.Count(a => a.Status == AppointmentStatus.Confirmed);
        var completed = all.Count(a => a.Status == AppointmentStatus.Completed);
        var cancelled = all.Count(a => a.Status == AppointmentStatus.Cancelled);
        var noShow = all.Count(a => a.Status == AppointmentStatus.NoShow);

        var startDay = today.AddDays(-3);
        var days = Enumerable.Range(0, 7).Select(i => startDay.AddDays(i)).ToList();
        var perDay = days.Select(d => new DailyBookingCountDto(
            d.ToString("MM-dd"),
            all.Count(a => DateOnly.FromDateTime(a.SlotStart.UtcDateTime) == d && a.Status != AppointmentStatus.Cancelled)
        )).ToList();

        return Ok(new DashboardSummaryDto(todayCount, pending, confirmed, completed, cancelled, noShow, perDay));
    }

    [HttpGet("appointments")]
    public async Task<ActionResult<IReadOnlyList<AppointmentDto>>> GetAppointments(
        [FromQuery] DateOnly? date,
        [FromQuery] Guid? doctorId,
        [FromQuery] AppointmentStatus? status,
        CancellationToken ct)
    {
        var list = await _appointmentRepo.GetFilteredAsync(date, doctorId, status, ct);
        return Ok(list.Select(AppointmentService.MapAppointment).ToList());
    }

    [HttpPost("doctors")]
    public async Task<ActionResult<DoctorDto>> CreateDoctor([FromBody] AdminCreateDoctorRequest request, CancellationToken ct)
    {
        var dept = await _db.Departments.FirstOrDefaultAsync(d => d.Id == request.DepartmentId, ct);
        if (dept is null)
            return BadRequest(new { message = "Department not found." });

        if (await _userManager.FindByEmailAsync(request.Email) is not null)
            return BadRequest(new { message = "Email already exists." });

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            Role = UserRole.Doctor,
            EmailConfirmed = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createRes = await _userManager.CreateAsync(user, request.Password);
        if (!createRes.Succeeded)
            return BadRequest(new { message = string.Join("; ", createRes.Errors.Select(e => e.Description)) });

        await _userManager.AddToRoleAsync(user, UserRole.Doctor.ToString());

        var doctor = new Doctor
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FullName = user.FullName,
            DepartmentId = dept.Id,
            DepartmentName = dept.Name,
            Qualification = request.Qualification,
            ExperienceYears = request.ExperienceYears,
            ConsultationFee = request.ConsultationFee
        };
        _db.Doctors.Add(doctor);

        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            _db.DoctorSchedules.Add(new DoctorSchedule
            {
                Id = Guid.NewGuid(),
                DoctorId = doctor.Id,
                DoctorName = user.FullName,
                DayOfWeek = day,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(17, 0),
                SlotMinutes = 30
            });
        }

        await _db.SaveChangesAsync(ct);
        _cache.Remove("doctors:all");
        _cache.Remove($"doctors:{dept.Id}");

        return Ok(new DoctorDto(doctor.Id, user.Id, user.FullName, user.Email!, dept.Id, dept.Name, doctor.Qualification, doctor.ExperienceYears, doctor.ConsultationFee));
    }

    [HttpPost("knowledge")]
    public async Task<ActionResult> AddKnowledge([FromBody] AdminCreateKnowledgeRequest request, CancellationToken ct)
    {
        var doc = new KnowledgeDocument
        {
            Id = Guid.NewGuid(),
            DepartmentId = request.DepartmentId,
            Title = request.Title.Trim(),
            Content = request.Content.Trim()
        };
        _db.KnowledgeDocuments.Add(doc);
        await _db.SaveChangesAsync(ct);
        return Ok(new { doc.Id, doc.Title });
    }
}
