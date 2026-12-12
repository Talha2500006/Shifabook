using System.ComponentModel.DataAnnotations;

namespace ShifaBook.Domain.DTOs;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required, MaxLength(120)] string FullName,
    string? Phone,
    DateOnly? DateOfBirth,
    string? Gender
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponse(
    string Token,
    Guid UserId,
    string Email,
    string FullName,
    string Role,
    DateTimeOffset ExpiresAt
);
