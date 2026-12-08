using StudentManagementAPI.DTOs;

namespace StudentManagementAPI.Services;

/// <summary>
/// Application service contract for Admission CRUD operations and caching.
/// </summary>
public interface IAdmissionService
{
    Task<IReadOnlyList<AdmissionResponse>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AdmissionResponse?> GetByIdAsync(int admissionId, CancellationToken cancellationToken = default);

    Task<AdmissionResponse> CreateAsync(CreateAdmissionRequest request, CancellationToken cancellationToken = default);

    Task<AdmissionResponse?> UpdateAsync(int admissionId, UpdateAdmissionRequest request, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int admissionId, CancellationToken cancellationToken = default);
}
