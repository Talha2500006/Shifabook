using Microsoft.AspNetCore.SignalR.Client;

namespace ShifaBook.Shared.UI.Services;

public class AppointmentHubClient : IAsyncDisposable
{
    private readonly ITokenStore _tokenStore;
    private readonly string _hubUrl;
    private HubConnection? _connection;

    public event Action<Guid, DateTimeOffset>? OnSlotBooked;
    public event Action<Guid, DateTimeOffset>? OnSlotFreed;
    public event Action<Guid, string>? OnStatusChanged;
    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public AppointmentHubClient(ITokenStore tokenStore, string apiBaseUrl)
    {
        _tokenStore = tokenStore;
        _hubUrl = $"{apiBaseUrl.TrimEnd('/')}/hubs/appointments";
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        if (_connection is not null)
        {
            if (_connection.State == HubConnectionState.Disconnected)
            {
                await _connection.StartAsync(ct);
            }
            return;
        }

        _connection = new HubConnectionBuilder()
            .WithUrl(_hubUrl, options =>
            {
                options.AccessTokenProvider = () => _tokenStore.GetTokenAsync();
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.On<Guid, DateTimeOffset>("SlotBooked", (doctorId, slotStart) =>
            OnSlotBooked?.Invoke(doctorId, slotStart));

        _connection.On<Guid, DateTimeOffset>("SlotFreed", (doctorId, slotStart) =>
            OnSlotFreed?.Invoke(doctorId, slotStart));

        _connection.On<Guid, string>("AppointmentStatusChanged", (appointmentId, status) =>
            OnStatusChanged?.Invoke(appointmentId, status));

        try
        {
            await _connection.StartAsync(ct);
        }
        catch
        {
            // Fallback polling handles disconnected state
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }
}
