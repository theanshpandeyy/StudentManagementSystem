using System.ComponentModel.DataAnnotations;

namespace StudentManagementAPI.DTOs;

/// <summary>
/// Request payload for atomically creating a student and an initial admission record.
/// Optional admission fields fall back to SQL Server default constraints when omitted.
/// </summary>
public sealed class StudentWithAdmissionCreateDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Course { get; set; } = string.Empty;

    public DateOnly? AdmissionDate { get; set; }

    [StringLength(30, MinimumLength = 1)]
    [RegularExpression(
        "^(Pending|Approved|Rejected)$",
        ErrorMessage = "Status must be 'Pending', 'Approved', or 'Rejected'.")]
    public string? Status { get; set; }
}

/// <summary>
/// Response payload containing both the created student and admission records.
/// </summary>
public sealed record StudentWithAdmissionResponse(
    StudentResponse Student,
    AdmissionResponse Admission);
