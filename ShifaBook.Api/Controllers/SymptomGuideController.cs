using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;

namespace ShifaBook.Api.Controllers;

[ApiController]
[Route("api/symptom-guide")]
[Authorize(Roles = "Patient")]
public class SymptomGuideController : ControllerBase
{
    private readonly ISymptomGuideService _symptomGuide;

    public SymptomGuideController(ISymptomGuideService symptomGuide)
    {
        _symptomGuide = symptomGuide;
    }

    [HttpPost("ask")]
    public async Task<ActionResult<SymptomGuideResponse>> Ask([FromBody] SymptomGuideRequest request, CancellationToken ct)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var userId))
        {
            return Unauthorized();
        }

        var result = await _symptomGuide.AskAsync(userId, request.Symptoms, ct);
        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new { message = result.Error });
        }

        return Ok(result.Data);
    }
}
