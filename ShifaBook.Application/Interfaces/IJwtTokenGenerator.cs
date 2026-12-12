using ShifaBook.Domain.Entities;

namespace ShifaBook.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTimeOffset ExpiresAt) GenerateToken(ApplicationUser user);
}
