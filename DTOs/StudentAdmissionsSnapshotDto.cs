namespace StudentManagementAPI.DTOs;

/// <summary>
/// Represents a student and their associated admissions retrieved via disconnected ADO.NET data access.
/// </summary>
public sealed record StudentAdmissionsSnapshotDto(
    int StudentId,
    string FullName,
    string Email,
    string Course,
    DateTime CreatedAt,
    IReadOnlyList<AdmissionResponse> Admissions);
