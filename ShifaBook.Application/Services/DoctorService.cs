using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;
using ShifaBook.Domain.Entities;

namespace ShifaBook.Application.Services;

public class DoctorService : IDoctorService
{
    private readonly IRepository<Department> _departmentRepo;
    private readonly IDoctorRepository _doctorRepo;
    private readonly ICacheService _cache;

    public DoctorService(
        IRepository<Department> departmentRepo,
        IDoctorRepository doctorRepo,
        ICacheService cache)
    {
        _departmentRepo = departmentRepo;
        _doctorRepo = doctorRepo;
        _cache = cache;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        var departments = await _departmentRepo.GetAllAsync(ct);
        return departments
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Name, d.Description))
            .ToList();
    }

    public async Task<IReadOnlyList<DoctorDto>> GetDoctorsAsync(Guid? departmentId, CancellationToken ct = default)
    {
        var cacheKey = departmentId.HasValue ? $"doctors:{departmentId}" : "doctors:all";
        return await _cache.GetOrCreateAsync(cacheKey, async () =>
        {
            var doctors = await _doctorRepo.GetDoctorsWithDetailsAsync(departmentId, ct);
            return (IReadOnlyList<DoctorDto>)doctors.Select(MapDoctor).ToList();
        }, TimeSpan.FromSeconds(60));
    }

    public async Task<DoctorDto?> GetDoctorAsync(Guid doctorId, CancellationToken ct = default)
    {
        var doctor = await _doctorRepo.GetDoctorWithDetailsAsync(doctorId, ct);
        return doctor is null ? null : MapDoctor(doctor);
    }

    private static DoctorDto MapDoctor(Doctor d) => new(
        d.Id,
        d.UserId,
        d.User.FullName,
        d.User.Email ?? string.Empty,
        d.DepartmentId,
        d.Department.Name,
        d.Qualification,
        d.ExperienceYears,
        d.ConsultationFee);
}
