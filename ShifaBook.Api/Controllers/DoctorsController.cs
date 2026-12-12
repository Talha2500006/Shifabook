using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;

namespace ShifaBook.Api.Controllers;

[ApiController]
[Route("api/doctors")]
[Authorize]
public class DoctorsController : ControllerBase
{
    private readonly IDoctorService _doctorService;
    private readonly ISlotService _slotService;

    public DoctorsController(IDoctorService doctorService, ISlotService slotService)
    {
        _doctorService = doctorService;
        _slotService = slotService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<DoctorDto>>> GetDoctors([FromQuery] Guid? departmentId, CancellationToken ct)
    {
        return Ok(await _doctorService.GetDoctorsAsync(departmentId, ct));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<DoctorDto>> GetDoctor(Guid id, CancellationToken ct)
    {
        var doctor = await _doctorService.GetDoctorAsync(id, ct);
        return doctor is null ? NotFound() : Ok(doctor);
    }

    [HttpGet("{id:guid}/slots")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<SlotDto>>> GetSlots(Guid id, [FromQuery] DateOnly? date, CancellationToken ct)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
        var slots = await _slotService.GetAvailableSlotsAsync(id, targetDate, ct);
        return Ok(slots);
    }
}
