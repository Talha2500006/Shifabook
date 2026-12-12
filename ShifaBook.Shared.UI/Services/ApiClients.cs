using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Enums;

namespace ShifaBook.Shared.UI.Services;

internal static class ApiJsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var err = await response.Content.ReadFromJsonAsync<ErrorPayload>(Default);
            if (!string.IsNullOrWhiteSpace(err?.Message))
            {
                return err.Message;
            }
        }
        catch
        {
            // Fall back to status code text
        }

        return $"Request failed ({(int)response.StatusCode} {response.ReasonPhrase}).";
    }

    private record ErrorPayload(string? Message);
}

public class AuthApiClient(IHttpClientFactory factory)
{
    private HttpClient Client => factory.CreateClient("ShifaBookApi");

    public async Task<(AuthResponse? Data, string? Error)> RegisterAsync(RegisterRequest request)
    {
        var resp = await Client.PostAsJsonAsync("api/auth/register", request, ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
        {
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        }

        var data = await resp.Content.ReadFromJsonAsync<AuthResponse>(ApiJsonOptions.Default);
        return (data, null);
    }

    public async Task<(AuthResponse? Data, string? Error)> LoginAsync(LoginRequest request)
    {
        var resp = await Client.PostAsJsonAsync("api/auth/login", request, ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
        {
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        }

        var data = await resp.Content.ReadFromJsonAsync<AuthResponse>(ApiJsonOptions.Default);
        return (data, null);
    }
}

public class DoctorApiClient(IHttpClientFactory factory)
{
    private HttpClient Client => factory.CreateClient("ShifaBookApi");

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync()
        => await Client.GetFromJsonAsync<List<DepartmentDto>>("api/departments", ApiJsonOptions.Default) ?? [];

    public async Task<IReadOnlyList<DoctorDto>> GetDoctorsAsync(Guid? departmentId = null)
    {
        var url = departmentId.HasValue ? $"api/doctors?departmentId={departmentId}" : "api/doctors";
        return await Client.GetFromJsonAsync<List<DoctorDto>>(url, ApiJsonOptions.Default) ?? [];
    }

    public async Task<DoctorDto?> GetDoctorAsync(Guid doctorId)
        => await Client.GetFromJsonAsync<DoctorDto>($"api/doctors/{doctorId}", ApiJsonOptions.Default);

    public async Task<IReadOnlyList<SlotDto>> GetSlotsAsync(Guid doctorId, DateOnly date)
        => await Client.GetFromJsonAsync<List<SlotDto>>($"api/doctors/{doctorId}/slots?date={date:yyyy-MM-dd}", ApiJsonOptions.Default) ?? [];
}

public class AppointmentApiClient(IHttpClientFactory factory)
{
    private HttpClient Client => factory.CreateClient("ShifaBookApi");

    public async Task<(AppointmentDto? Data, string? Error)> BookAsync(BookAppointmentRequest request)
    {
        var resp = await Client.PostAsJsonAsync("api/appointments", request, ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
        {
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        }

        var data = await resp.Content.ReadFromJsonAsync<AppointmentDto>(ApiJsonOptions.Default);
        return (data, null);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetMyAppointmentsAsync()
        => await Client.GetFromJsonAsync<List<AppointmentDto>>("api/appointments/my", ApiJsonOptions.Default) ?? [];

    public async Task<(AppointmentDto? Data, string? Error)> CancelAsync(Guid appointmentId)
    {
        var resp = await Client.PutAsync($"api/appointments/{appointmentId}/cancel", null);
        if (!resp.IsSuccessStatusCode)
        {
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        }

        var data = await resp.Content.ReadFromJsonAsync<AppointmentDto>(ApiJsonOptions.Default);
        return (data, null);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetDoctorAppointmentsAsync(DateOnly date)
        => await Client.GetFromJsonAsync<List<AppointmentDto>>($"api/doctor/appointments?date={date:yyyy-MM-dd}", ApiJsonOptions.Default) ?? [];

    public async Task<(AppointmentDto? Data, string? Error)> UpdateStatusAsync(Guid appointmentId, AppointmentStatus status)
    {
        var resp = await Client.PutAsJsonAsync($"api/appointments/{appointmentId}/status", new UpdateAppointmentStatusRequest(status), ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
        {
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        }

        var data = await resp.Content.ReadFromJsonAsync<AppointmentDto>(ApiJsonOptions.Default);
        return (data, null);
    }

    public async Task<IReadOnlyList<NotificationDto>> GetMyNotificationsAsync()
        => await Client.GetFromJsonAsync<List<NotificationDto>>("api/notifications", ApiJsonOptions.Default) ?? [];

    public async Task<(ConsultationNoteDto? Data, string? Error)> SaveNoteAsync(Guid appointmentId, ConsultationNoteRequest req)
    {
        var resp = await Client.PostAsJsonAsync($"api/appointments/{appointmentId}/notes", req, ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        return (await resp.Content.ReadFromJsonAsync<ConsultationNoteDto>(ApiJsonOptions.Default), null);
    }

    public async Task<IReadOnlyList<DoctorScheduleItemDto>> GetDoctorWeeklyScheduleAsync()
        => await Client.GetFromJsonAsync<List<DoctorScheduleItemDto>>("api/doctor/schedule", ApiJsonOptions.Default) ?? [];

    public async Task<string?> UpdateDoctorWeeklyScheduleAsync(UpdateDoctorScheduleRequest req)
    {
        var resp = await Client.PutAsJsonAsync("api/doctor/schedule", req, ApiJsonOptions.Default);
        return resp.IsSuccessStatusCode ? null : await ApiJsonOptions.ReadErrorMessageAsync(resp);
    }
}

public class AdminApiClient(IHttpClientFactory factory)
{
    private HttpClient Client => factory.CreateClient("ShifaBookApi");

    public async Task<DashboardSummaryDto?> GetSummaryAsync()
        => await Client.GetFromJsonAsync<DashboardSummaryDto>("api/admin/dashboard/summary", ApiJsonOptions.Default);

    public async Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync(DateOnly? date, Guid? doctorId, AppointmentStatus? status)
    {
        var query = new List<string>();
        if (date.HasValue) query.Add($"date={date:yyyy-MM-dd}");
        if (doctorId.HasValue) query.Add($"doctorId={doctorId}");
        if (status.HasValue) query.Add($"status={status}");
        var url = query.Count > 0 ? $"api/admin/appointments?{string.Join("&", query)}" : "api/admin/appointments";
        return await Client.GetFromJsonAsync<List<AppointmentDto>>(url, ApiJsonOptions.Default) ?? [];
    }

    public async Task<(DoctorDto? Data, string? Error)> CreateDoctorAsync(AdminCreateDoctorRequest req)
    {
        var resp = await Client.PostAsJsonAsync("api/admin/doctors", req, ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        return (await resp.Content.ReadFromJsonAsync<DoctorDto>(ApiJsonOptions.Default), null);
    }

    public async Task<string?> AddKnowledgeAsync(AdminCreateKnowledgeRequest req)
    {
        var resp = await Client.PostAsJsonAsync("api/admin/knowledge", req, ApiJsonOptions.Default);
        return resp.IsSuccessStatusCode ? null : await ApiJsonOptions.ReadErrorMessageAsync(resp);
    }
}

public class SymptomGuideApiClient(IHttpClientFactory factory)
{
    private HttpClient Client => factory.CreateClient("ShifaBookApi");

    public async Task<(SymptomGuideResponse? Data, string? Error)> AskAsync(string symptoms)
    {
        var resp = await Client.PostAsJsonAsync("api/symptom-guide/ask", new SymptomGuideRequest(symptoms), ApiJsonOptions.Default);
        if (!resp.IsSuccessStatusCode)
        {
            return (null, await ApiJsonOptions.ReadErrorMessageAsync(resp));
        }

        var data = await resp.Content.ReadFromJsonAsync<SymptomGuideResponse>(ApiJsonOptions.Default);
        return (data, null);
    }
}
