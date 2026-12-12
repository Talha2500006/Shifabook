using System.Text.Json;
using Microsoft.JSInterop;
using ShifaBook.Domain.DTOs;
using ShifaBook.Shared.UI.Services;

namespace ShifaBook.Web.Services;

public class BrowserTokenStore(IJSRuntime js) : ITokenStore
{
    private const string Key = "shifabook_jwt";

    public async Task<string?> GetTokenAsync()
        => await js.InvokeAsync<string?>("localStorage.getItem", Key);

    public async Task SetTokenAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            await js.InvokeVoidAsync("localStorage.removeItem", Key);
        else
            await js.InvokeVoidAsync("localStorage.setItem", Key, token);
    }
}

public class BrowserLocalStore(IJSRuntime js) : ILocalStore
{
    private const string Key = "shifabook_my_appointments";

    public async Task SaveAppointmentsAsync(IReadOnlyList<AppointmentDto> appointments)
    {
        var json = JsonSerializer.Serialize(appointments);
        await js.InvokeVoidAsync("localStorage.setItem", Key, json);
    }

    public async Task<IReadOnlyList<AppointmentDto>> GetAppointmentsAsync()
    {
        var json = await js.InvokeAsync<string?>("localStorage.getItem", Key);
        if (string.IsNullOrWhiteSpace(json))
            return Array.Empty<AppointmentDto>();

        return JsonSerializer.Deserialize<List<AppointmentDto>>(json) ?? [];
    }
}
