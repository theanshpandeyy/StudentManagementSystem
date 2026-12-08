using Microsoft.AspNetCore.Mvc;
using StudentManagementAPI.DTOs;
using StudentManagementAPI.Services;

namespace StudentManagementAPI.Controllers;

[ApiController]
[Route("api/admissions")]
[Produces("application/json")]
public sealed class AdmissionsController : ControllerBase
{
    private readonly IAdmissionService _admissionService;

    public AdmissionsController(IAdmissionService admissionService)
    {
        ArgumentNullException.ThrowIfNull(admissionService);
        _admissionService = admissionService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AdmissionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdmissionResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var admissions = await _admissionService.GetAllAsync(cancellationToken);
        return Ok(admissions);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(AdmissionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdmissionResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var admission = await _admissionService.GetByIdAsync(id, cancellationToken);
        if (admission is null)
        {
            return AdmissionNotFoundProblem(id);
        }

        return Ok(admission);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AdmissionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdmissionResponse>> Create(
        [FromBody] CreateAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _admissionService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AdmissionId }, created);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(AdmissionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AdmissionResponse>> Update(
        int id,
        [FromBody] UpdateAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var updated = await _admissionService.UpdateAsync(id, request, cancellationToken);
        if (updated is null)
        {
            return AdmissionNotFoundProblem(id);
        }

        return Ok(updated);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var deleted = await _admissionService.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return AdmissionNotFoundProblem(id);
        }

        return NoContent();
    }

    private ActionResult InvalidIdProblem(int id) =>
        Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid admission ID",
            detail: $"Admission ID '{id}' must be greater than zero.");

    private ActionResult AdmissionNotFoundProblem(int id) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Admission not found",
            detail: $"No admission was found with ID {id}.");
}
