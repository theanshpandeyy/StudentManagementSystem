using System.ComponentModel.DataAnnotations;
using StudentManagementAPI.Models;

namespace StudentManagementAPI.DTOs;

/// <summary>
/// Request payload for creating a new student record.
/// </summary>
public sealed class CreateStudentRequest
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
}

/// <summary>
/// Request payload for updating an existing student record.
/// </summary>
public sealed class UpdateStudentRequest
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
}

/// <summary>
/// Response payload representing a student returned by the API.
/// </summary>
public sealed record StudentResponse(
    int StudentId,
    string FullName,
    string Email,
    string Course,
    DateTime CreatedAt)
{
    public static StudentResponse FromModel(Student student) =>
        new(
            student.StudentId,
            student.FullName,
            student.Email,
            student.Course,
            student.CreatedAt);
}
