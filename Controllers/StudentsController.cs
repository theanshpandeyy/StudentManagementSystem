using Microsoft.AspNetCore.Mvc;
using StudentManagementAPI.DTOs;
using StudentManagementAPI.Services;

namespace StudentManagementAPI.Controllers;

[ApiController]
[Route("api/students")]
[Produces("application/json")]
public sealed class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;

    public StudentsController(IStudentService studentService)
    {
        ArgumentNullException.ThrowIfNull(studentService);
        _studentService = studentService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StudentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var students = await _studentService.GetAllAsync(cancellationToken);
        return Ok(students);
    }

    [HttpGet("with-admissions/disconnected")]
    [ProducesResponseType(typeof(IReadOnlyList<StudentAdmissionsSnapshotDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentAdmissionsSnapshotDto>>> GetWithAdmissionsDisconnected(
        CancellationToken cancellationToken)
    {
        var snapshot = await _studentService.GetStudentsWithAdmissionsDisconnectedAsync(cancellationToken);
        return Ok(snapshot);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var student = await _studentService.GetByIdAsync(id, cancellationToken);
        if (student is null)
        {
            return StudentNotFoundProblem(id);
        }

        return Ok(student);
    }

    [HttpPost]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentResponse>> Create(
        [FromBody] CreateStudentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _studentService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.StudentId }, created);
    }

    [HttpPost("enroll")]
    [ProducesResponseType(typeof(StudentWithAdmissionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentWithAdmissionResponse>> Enroll(
        [FromBody] StudentWithAdmissionCreateDto request,
        CancellationToken cancellationToken)
    {
        var enrolled = await _studentService.CreateStudentWithAdmissionAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = enrolled.Student.StudentId }, enrolled);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(StudentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StudentResponse>> Update(
        int id,
        [FromBody] UpdateStudentRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var updated = await _studentService.UpdateAsync(id, request, cancellationToken);
        if (updated is null)
        {
            return StudentNotFoundProblem(id);
        }

        return Ok(updated);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var deleted = await _studentService.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return StudentNotFoundProblem(id);
        }

        return NoContent();
    }

    [HttpDelete("{id}/cascade")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCascade(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return InvalidIdProblem(id);
        }

        var deleted = await _studentService.DeleteStudentCascadeAsync(id, cancellationToken);
        if (!deleted)
        {
            return StudentNotFoundProblem(id);
        }

        return NoContent();
    }

    private ActionResult InvalidIdProblem(int id) =>
        Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Invalid student ID",
            detail: $"Student ID '{id}' must be greater than zero.");

    private ActionResult StudentNotFoundProblem(int id) =>
        Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Student not found",
            detail: $"No student was found with ID {id}.");
}
