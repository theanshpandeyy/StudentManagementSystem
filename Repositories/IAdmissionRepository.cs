using StudentManagementAPI.Models;

namespace StudentManagementAPI.Repositories;

/// <summary>
/// Data access contract for connected CRUD operations on dbo.Admissions.
/// </summary>
public interface IAdmissionRepository
{
    Task<IReadOnlyList<Admission>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Admission?> GetByIdAsync(int admissionId, CancellationToken cancellationToken = default);

    Task<Admission> CreateAsync(int studentId, DateOnly? admissionDate = null, string? status = null, CancellationToken cancellationToken = default);

    Task<Admission?> UpdateAsync(int admissionId, int studentId, DateOnly admissionDate, string status, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int admissionId, CancellationToken cancellationToken = default);
}
