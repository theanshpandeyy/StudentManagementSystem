using StudentManagementAPI.DTOs;
using StudentManagementAPI.Models;

namespace StudentManagementAPI.Repositories;

/// <summary>
/// Data access contract for connected CRUD and disconnected snapshot operations on dbo.Students.
/// </summary>
public interface IStudentRepository
{
    Task<IReadOnlyList<Student>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentAdmissionsSnapshotDto>> GetStudentsWithAdmissionsDisconnectedAsync(CancellationToken cancellationToken = default);

    Task<Student?> GetByIdAsync(int studentId, CancellationToken cancellationToken = default);

    Task<Student> CreateAsync(string fullName, string email, string course, CancellationToken cancellationToken = default);

    Task<(Student Student, Admission Admission)> CreateStudentWithAdmissionAsync(
        string fullName,
        string email,
        string course,
        DateOnly? admissionDate = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<Student?> UpdateAsync(int studentId, string fullName, string email, string course, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int studentId, CancellationToken cancellationToken = default);

    Task<bool> DeleteStudentCascadeAsync(int studentId, CancellationToken cancellationToken = default);
}
