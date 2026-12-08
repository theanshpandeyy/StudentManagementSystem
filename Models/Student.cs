namespace StudentManagementAPI.Models;

/// <summary>
/// Represents a row in the dbo.Students table.
/// </summary>
public sealed class Student
{
    public int StudentId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Course { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
