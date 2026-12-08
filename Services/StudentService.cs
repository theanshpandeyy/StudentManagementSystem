using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using StudentManagementAPI.DTOs;
using StudentManagementAPI.Options;
using StudentManagementAPI.Repositories;

namespace StudentManagementAPI.Services;

/// <summary>
/// Coordinates Student CRUD operations with configurable in-memory caching and invalidation.
/// </summary>
public sealed class StudentService : IStudentService
{
    private const string AllStudentsCacheKey = "students:all";
    internal const string StudentAdmissionsSnapshotCacheKey = "students:admissions:snapshot";

    private static readonly object _studentCacheLock = new();
    private static readonly object _snapshotCacheLock = new();
    private static long _studentCacheVersion;
    private static long _snapshotCacheVersion;

    private readonly IStudentRepository _studentRepository;
    private readonly IMemoryCache _cache;
    private readonly CacheSettings _cacheSettings;
    private readonly ILogger<StudentService> _logger;

    public StudentService(
        IStudentRepository studentRepository,
        IMemoryCache cache,
        IOptions<CacheSettings> cacheOptions,
        ILogger<StudentService> logger)
    {
        ArgumentNullException.ThrowIfNull(studentRepository);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(cacheOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _studentRepository = studentRepository;
        _cache = cache;
        _cacheSettings = cacheOptions.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<StudentResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        long readVersion;
        lock (_studentCacheLock)
        {
            if (_cacheSettings.Enabled &&
                _cache.TryGetValue(AllStudentsCacheKey, out IReadOnlyList<StudentResponse>? cachedStudents) &&
                cachedStudents is not null)
            {
                _logger.LogDebug("Cache hit for {CacheKey}", AllStudentsCacheKey);
                return cachedStudents;
            }

            readVersion = _studentCacheVersion;
        }

        var students = await _studentRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var response = students.Select(StudentResponse.FromModel).ToList();

        var cached = false;
        lock (_studentCacheLock)
        {
            if (_cacheSettings.Enabled && _studentCacheVersion == readVersion)
            {
                _cache.Set(AllStudentsCacheKey, response, CreateCacheEntryOptions());
                cached = true;
            }
        }

        if (cached)
        {
            _logger.LogDebug("Cached {Count} students under {CacheKey}", response.Count, AllStudentsCacheKey);
        }

        return response;
    }

    public async Task<IReadOnlyList<StudentAdmissionsSnapshotDto>> GetStudentsWithAdmissionsDisconnectedAsync(
        CancellationToken cancellationToken = default)
    {
        long readVersion;
        lock (_snapshotCacheLock)
        {
            if (_cacheSettings.Enabled &&
                _cache.TryGetValue(StudentAdmissionsSnapshotCacheKey, out IReadOnlyList<StudentAdmissionsSnapshotDto>? cachedSnapshot) &&
                cachedSnapshot is not null)
            {
                _logger.LogDebug("Cache hit for {CacheKey}", StudentAdmissionsSnapshotCacheKey);
                return cachedSnapshot;
            }

            readVersion = _snapshotCacheVersion;
        }

        var snapshot = await _studentRepository
            .GetStudentsWithAdmissionsDisconnectedAsync(cancellationToken)
            .ConfigureAwait(false);

        var cached = false;
        lock (_snapshotCacheLock)
        {
            if (_cacheSettings.Enabled && _snapshotCacheVersion == readVersion)
            {
                _cache.Set(StudentAdmissionsSnapshotCacheKey, snapshot, CreateCacheEntryOptions());
                cached = true;
            }
        }

        if (cached)
        {
            _logger.LogDebug(
                "Cached {Count} student-admission snapshots under {CacheKey}",
                snapshot.Count,
                StudentAdmissionsSnapshotCacheKey);
        }

        return snapshot;
    }

    public async Task<StudentResponse?> GetByIdAsync(int studentId, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetStudentCacheKey(studentId);
        long readVersion;
        lock (_studentCacheLock)
        {
            if (_cacheSettings.Enabled &&
                _cache.TryGetValue(cacheKey, out StudentResponse? cachedStudent) &&
                cachedStudent is not null)
            {
                _logger.LogDebug("Cache hit for {CacheKey}", cacheKey);
                return cachedStudent;
            }

            readVersion = _studentCacheVersion;
        }

        var student = await _studentRepository.GetByIdAsync(studentId, cancellationToken).ConfigureAwait(false);
        if (student is null)
        {
            return null;
        }

        var response = StudentResponse.FromModel(student);
        var cached = false;
        lock (_studentCacheLock)
        {
            if (_cacheSettings.Enabled && _studentCacheVersion == readVersion)
            {
                _cache.Set(cacheKey, response, CreateCacheEntryOptions());
                cached = true;
            }
        }

        if (cached)
        {
            _logger.LogDebug("Cached student {StudentId} under {CacheKey}", studentId, cacheKey);
        }

        return response;
    }

    public async Task<StudentResponse> CreateAsync(CreateStudentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BumpStudentAndSnapshotVersions();
        var created = await _studentRepository.CreateAsync(
            request.FullName.Trim(),
            request.Email.Trim(),
            request.Course.Trim(),
            cancellationToken).ConfigureAwait(false);

        InvalidateCache(created.StudentId);
        return StudentResponse.FromModel(created);
    }

    public async Task<StudentWithAdmissionResponse> CreateStudentWithAdmissionAsync(
        StudentWithAdmissionCreateDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BumpStudentAndSnapshotVersions();
        AdmissionService.BumpAdmissionVersion();

        var (createdStudent, createdAdmission) = await _studentRepository.CreateStudentWithAdmissionAsync(
            request.FullName.Trim(),
            request.Email.Trim(),
            request.Course.Trim(),
            request.AdmissionDate,
            request.Status?.Trim(),
            cancellationToken).ConfigureAwait(false);

        InvalidateCache(createdStudent.StudentId);
        AdmissionService.InvalidateAllAdmissionCaches();

        return new StudentWithAdmissionResponse(
            StudentResponse.FromModel(createdStudent),
            AdmissionResponse.FromModel(createdAdmission));
    }

    public async Task<StudentResponse?> UpdateAsync(int studentId, UpdateStudentRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BumpStudentAndSnapshotVersions();
        var updated = await _studentRepository.UpdateAsync(
            studentId,
            request.FullName.Trim(),
            request.Email.Trim(),
            request.Course.Trim(),
            cancellationToken).ConfigureAwait(false);

        if (updated is null)
        {
            return null;
        }

        InvalidateCache(studentId);
        return StudentResponse.FromModel(updated);
    }

    public async Task<bool> DeleteAsync(int studentId, CancellationToken cancellationToken = default)
    {
        BumpStudentAndSnapshotVersions();
        var deleted = await _studentRepository.DeleteAsync(studentId, cancellationToken).ConfigureAwait(false);
        if (!deleted)
        {
            return false;
        }

        InvalidateCache(studentId);
        return true;
    }

    public async Task<bool> DeleteStudentCascadeAsync(int studentId, CancellationToken cancellationToken = default)
    {
        BumpStudentAndSnapshotVersions();
        AdmissionService.BumpAdmissionVersion();

        var deleted = await _studentRepository.DeleteStudentCascadeAsync(studentId, cancellationToken).ConfigureAwait(false);
        if (!deleted)
        {
            return false;
        }

        InvalidateCache(studentId);
        AdmissionService.InvalidateAllAdmissionCaches();
        return true;
    }

    internal static void BumpSnapshotVersion()
    {
        lock (_snapshotCacheLock)
        {
            _snapshotCacheVersion++;
        }
    }

    internal static void InvalidateSnapshotCache(IMemoryCache cache)
    {
        lock (_snapshotCacheLock)
        {
            _snapshotCacheVersion++;
            cache.Remove(StudentAdmissionsSnapshotCacheKey);
        }
    }

    private static void BumpStudentAndSnapshotVersions()
    {
        lock (_studentCacheLock)
        {
            _studentCacheVersion++;
        }

        BumpSnapshotVersion();
    }

    private static string GetStudentCacheKey(int studentId) => $"students:{studentId}";

    private MemoryCacheEntryOptions CreateCacheEntryOptions() =>
        new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromSeconds(_cacheSettings.AbsoluteExpirationSeconds))
            .SetSlidingExpiration(TimeSpan.FromSeconds(_cacheSettings.SlidingExpirationSeconds));

    private void InvalidateCache(int studentId)
    {
        lock (_studentCacheLock)
        {
            _studentCacheVersion++;
            _cache.Remove(AllStudentsCacheKey);
            _cache.Remove(GetStudentCacheKey(studentId));
        }

        InvalidateSnapshotCache(_cache);
        _logger.LogDebug(
            "Invalidated student cache entries for list, student {StudentId}, and student-admissions snapshot",
            studentId);
    }
}
