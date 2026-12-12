using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.DTOs;

namespace ShifaBook.Api.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]
public class DepartmentsController : ControllerBase
{
    private readonly IDoctorService _doctorService;

    public DepartmentsController(IDoctorService doctorService)
    {
        _doctorService = doctorService;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> GetAll(CancellationToken ct)
    {
        return Ok(await _doctorService.GetDepartmentsAsync(ct));
    }
}
