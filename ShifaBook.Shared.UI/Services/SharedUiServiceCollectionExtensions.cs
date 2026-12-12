using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace ShifaBook.Shared.UI.Services;

public static class SharedUiServiceCollectionExtensions
{
    public static IServiceCollection AddShifaBookSharedUi(this IServiceCollection services, string apiBaseUrl)
    {
        services.AddAuthorizationCore();
        services.AddScoped<AuthStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<AuthStateProvider>());
        services.AddScoped<AuthHeaderHandler>();

        services.AddHttpClient("ShifaBookApi", client =>
        {
            client.BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/");
        }).AddHttpMessageHandler<AuthHeaderHandler>();

        services.AddScoped<AuthApiClient>();
        services.AddScoped<DoctorApiClient>();
        services.AddScoped<AppointmentApiClient>();
        services.AddScoped<AdminApiClient>();
        services.AddScoped<SymptomGuideApiClient>();
        services.AddScoped(sp => new AppointmentHubClient(sp.GetRequiredService<ITokenStore>(), apiBaseUrl));

        return services;
    }
}
