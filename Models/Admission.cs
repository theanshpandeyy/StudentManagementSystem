namespace StudentManagementAPI.Models;

/// <summary>
/// Represents a row in the dbo.Admissions table.
/// </summary>
public sealed class Admission
{
    public int AdmissionId { get; set; }

    public int StudentId { get; set; }

    public DateOnly AdmissionDate { get; set; }

    public string Status { get; set; } = string.Empty;
}
