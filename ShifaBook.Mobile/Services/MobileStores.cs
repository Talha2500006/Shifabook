using SQLite;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Enums;
using ShifaBook.Shared.UI.Services;

namespace ShifaBook.Mobile.Services;

public class MauiTokenStore : ITokenStore
{
    private const string Key = "shifabook_jwt";

    public Task<string?> GetTokenAsync()
    {
        var token = Preferences.Default.Get<string?>(Key, null);
        return Task.FromResult(token);
    }

    public Task SetTokenAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            Preferences.Default.Remove(Key);
        else
            Preferences.Default.Set(Key, token);

        return Task.CompletedTask;
    }
}

public class SqliteLocalStore : ILocalStore
{
    private SQLiteAsyncConnection? _conn;

    private async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_conn is not null)
            return _conn;

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "shifabook.db3");
        _conn = new SQLiteAsyncConnection(dbPath);
        await _conn.CreateTableAsync<CachedAppointmentRow>();
        return _conn;
    }

    public async Task SaveAppointmentsAsync(IReadOnlyList<AppointmentDto> appointments)
    {
        var db = await GetConnectionAsync();
        await db.DeleteAllAsync<CachedAppointmentRow>();
        var rows = appointments.Select(a => new CachedAppointmentRow
        {
            Id = a.Id.ToString(),
            PatientId = a.PatientId.ToString(),
            PatientName = a.PatientName,
            DoctorId = a.DoctorId.ToString(),
            DoctorName = a.DoctorName,
            DepartmentName = a.DepartmentName,
            SlotStartTicks = a.SlotStart.UtcTicks,
            SlotEndTicks = a.SlotEnd.UtcTicks,
            Status = a.Status.ToString(),
            Reason = a.Reason,
            CreatedAtTicks = a.CreatedAt.UtcTicks
        });
        await db.InsertAllAsync(rows);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync()
    {
        var db = await GetConnectionAsync();
        var rows = await db.Table<CachedAppointmentRow>().ToListAsync();
        return rows.Select(r => new AppointmentDto(
            Guid.Parse(r.Id),
            Guid.Parse(r.PatientId),
            r.PatientName,
            Guid.Parse(r.DoctorId),
            r.DoctorName,
            r.DepartmentName,
            new DateTimeOffset(r.SlotStartTicks, TimeSpan.Zero),
            new DateTimeOffset(r.SlotEndTicks, TimeSpan.Zero),
            Enum.TryParse<AppointmentStatus>(r.Status, out var st) ? st : AppointmentStatus.Pending,
            r.Reason,
            new DateTimeOffset(r.CreatedAtTicks, TimeSpan.Zero)
        )).OrderByDescending(a => a.SlotStart).ToList();
    }

    [Table("cached_appointments")]
    public class CachedAppointmentRow
    {
        [PrimaryKey]
        public string Id { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string DoctorId { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public long SlotStartTicks { get; set; }
        public long SlotEndTicks { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Reason { get; set; }
        public long CreatedAtTicks { get; set; }
    }
}
