using System.ComponentModel.DataAnnotations;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Domain.DTOs;

public record DepartmentDto(Guid Id, string Name, string Description);

public record DoctorDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    Guid DepartmentId,
    string DepartmentName,
    string Qualification,
    int ExperienceYears,
    decimal ConsultationFee
);

public record SlotDto(
    DateTimeOffset SlotStart,
    DateTimeOffset SlotEnd,
    bool IsAvailable
);

public record BookAppointmentRequest(
    [Required] Guid DoctorId,
    [Required] DateTimeOffset SlotStart,
    [MaxLength(500)] string? Reason
);

public record AppointmentDto(
    Guid Id,
    Guid PatientId,
    string PatientName,
    Guid DoctorId,
    string DoctorName,
    string DepartmentName,
    DateTimeOffset SlotStart,
    DateTimeOffset SlotEnd,
    AppointmentStatus Status,
    string? Reason,
    DateTimeOffset CreatedAt
);

public record UpdateAppointmentStatusRequest(
    [Required] AppointmentStatus Status
);

public record NotificationDto(
    Guid Id,
    Guid AppointmentId,
    string Message,
    NotificationStatus Status,
    DateTimeOffset CreatedAt
);

public record DailyBookingCountDto(string Date, int Count);

public record DashboardSummaryDto(
    int TodayCount,
    int PendingCount,
    int ConfirmedCount,
    int CompletedCount,
    int CancelledCount,
    int NoShowCount,
    List<DailyBookingCountDto> BookingsPerDay
);

public record ConsultationNoteRequest(
    [Required, MaxLength(200)] string Diagnosis,
    [Required, MaxLength(2000)] string Notes
);

public record ConsultationNoteDto(
    Guid Id,
    Guid AppointmentId,
    string Diagnosis,
    string Notes,
    DateTimeOffset CreatedAt
);

public record DoctorScheduleItemDto(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int SlotMinutes
);

public record UpdateDoctorScheduleRequest(
    [Required] List<DoctorScheduleItemDto> Schedules
);

public record AdminCreateDoctorRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required, MaxLength(120)] string FullName,
    [Required] Guid DepartmentId,
    [Required, MaxLength(200)] string Qualification,
    int ExperienceYears,
    decimal ConsultationFee
);

public record AdminCreateKnowledgeRequest(
    Guid? DepartmentId,
    [Required, MaxLength(200)] string Title,
    [Required] string Content
);

public record SymptomGuideRequest(
    [Required, MinLength(3), MaxLength(1000)] string Symptoms
);

public record SymptomGuideResponse(
    string Department,
    string Explanation,
    bool IsEmergency,
    bool UsedFallback
);
