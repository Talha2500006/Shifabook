using ShifaBook.Domain.DTOs;

namespace ShifaBook.Application.Interfaces;

public record AuthResult(bool Succeeded, AuthResponse? Response, string? Error);

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
