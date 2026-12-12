namespace ShifaBook.Domain.Enums;

public enum UserRole
{
    Patient,
    Doctor,
    Admin
}

public enum AppointmentStatus
{
    Pending,
    Confirmed,
    Completed,
    Cancelled,
    NoShow
}

public enum NotificationStatus
{
    Pending,
    Sent,
    Failed
}
