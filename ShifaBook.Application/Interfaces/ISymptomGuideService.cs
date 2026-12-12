using ShifaBook.Domain.DTOs;

namespace ShifaBook.Application.Interfaces;

public interface ISymptomGuideService
{
    Task<ServiceResult<SymptomGuideResponse>> AskAsync(Guid userId, string symptoms, CancellationToken ct = default);
}
