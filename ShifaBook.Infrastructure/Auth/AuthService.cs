using Microsoft.AspNetCore.Identity;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Infrastructure.Auth;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly AppDbContext _db;
    private readonly IJwtTokenGenerator _jwtGenerator;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        AppDbContext db,
        IJwtTokenGenerator jwtGenerator)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _db = db;
        _jwtGenerator = jwtGenerator;
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
        {
            return new AuthResult(false, null, "An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            Phone = request.Phone,
            PhoneNumber = request.Phone,
            Role = UserRole.Patient,
            EmailConfirmed = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            return new AuthResult(false, null, errors);
        }

        var roleName = UserRole.Patient.ToString();
        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }
        await _userManager.AddToRoleAsync(user, roleName);

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            FullName = user.FullName,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender
        };
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync(cancellationToken);

        var (token, expiresAt) = _jwtGenerator.GenerateToken(user);
        return new AuthResult(true, new AuthResponse(token, user.Id, user.Email!, user.FullName, roleName, expiresAt), null);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            return new AuthResult(false, null, "Invalid email or password.");
        }

        var (token, expiresAt) = _jwtGenerator.GenerateToken(user);
        return new AuthResult(true, new AuthResponse(token, user.Id, user.Email!, user.FullName, user.Role.ToString(), expiresAt), null);
    }
}
