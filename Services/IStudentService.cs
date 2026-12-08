using StudentManagementAPI.DTOs;

namespace StudentManagementAPI.Services;

/// <summary>
/// Application service contract for Student CRUD operations and caching.
/// </summary>
public interface IStudentService
{
    Task<IReadOnlyList<StudentResponse>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentAdmissionsSnapshotDto>> GetStudentsWithAdmissionsDisconnectedAsync(CancellationToken cancellationToken = default);

    Task<StudentResponse?> GetByIdAsync(int studentId, CancellationToken cancellationToken = default);

    Task<StudentResponse> CreateAsync(CreateStudentRequest request, CancellationToken cancellationToken = default);

    Task<StudentWithAdmissionResponse> CreateStudentWithAdmissionAsync(
        StudentWithAdmissionCreateDto request,
        CancellationToken cancellationToken = default);

    Task<StudentResponse?> UpdateAsync(int studentId, UpdateStudentRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int studentId, CancellationToken cancellationToken = default);

    Task<bool> DeleteStudentCascadeAsync(int studentId, CancellationToken cancellationToken = default);
}
