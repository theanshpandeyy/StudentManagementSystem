using System.ComponentModel.DataAnnotations;
using StudentManagementAPI.Models;

namespace StudentManagementAPI.DTOs;

/// <summary>
/// Request payload for creating a new admission record.
/// Optional fields fall back to SQL Server default constraints when omitted.
/// </summary>
public sealed class CreateAdmissionRequest
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "StudentId must be greater than zero.")]
    public int StudentId { get; set; }

    public DateOnly? AdmissionDate { get; set; }

    [StringLength(30, MinimumLength = 1)]
    [RegularExpression(
        "^(Pending|Approved|Rejected)$",
        ErrorMessage = "Status must be 'Pending', 'Approved', or 'Rejected'.")]
    public string? Status { get; set; }
}

/// <summary>
/// Request payload for updating an existing admission record.
/// </summary>
public sealed class UpdateAdmissionRequest
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "StudentId must be greater than zero.")]
    public int StudentId { get; set; }

    [Required]
    public DateOnly AdmissionDate { get; set; }

    [Required]
    [StringLength(30, MinimumLength = 1)]
    [RegularExpression(
        "^(Pending|Approved|Rejected)$",
        ErrorMessage = "Status must be 'Pending', 'Approved', or 'Rejected'.")]
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Response payload representing an admission returned by the API.
/// </summary>
public sealed record AdmissionResponse(
    int AdmissionId,
    int StudentId,
    DateOnly AdmissionDate,
    string Status)
{
    public static AdmissionResponse FromModel(Admission admission) =>
        new(
            admission.AdmissionId,
            admission.StudentId,
            admission.AdmissionDate,
            admission.Status);
}
