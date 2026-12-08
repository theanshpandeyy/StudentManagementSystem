using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using StudentManagementAPI.DTOs;
using StudentManagementAPI.Options;
using StudentManagementAPI.Repositories;

namespace StudentManagementAPI.Services;

/// <summary>
/// Coordinates Admission CRUD operations with configurable in-memory caching and invalidation.
/// </summary>
public sealed class AdmissionService : IAdmissionService
{
    private const string AllAdmissionsCacheKey = "admissions:all";
    private static readonly object _admissionCacheLock = new();
    private static CancellationTokenSource _admissionCacheTokenSource = new();
    private static long _admissionCacheVersion;

    private readonly IAdmissionRepository _admissionRepository;
    private readonly IMemoryCache _cache;
    private readonly CacheSettings _cacheSettings;
    private readonly ILogger<AdmissionService> _logger;

    public AdmissionService(
        IAdmissionRepository admissionRepository,
        IMemoryCache cache,
        IOptions<CacheSettings> cacheOptions,
        ILogger<AdmissionService> logger)
    {
        ArgumentNullException.ThrowIfNull(admissionRepository);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(cacheOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _admissionRepository = admissionRepository;
        _cache = cache;
        _cacheSettings = cacheOptions.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AdmissionResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        long readVersion;
        CancellationToken cacheToken;
        lock (_admissionCacheLock)
        {
            if (_cacheSettings.Enabled &&
                _cache.TryGetValue(AllAdmissionsCacheKey, out IReadOnlyList<AdmissionResponse>? cachedAdmissions) &&
                cachedAdmissions is not null)
            {
                _logger.LogDebug("Cache hit for {CacheKey}", AllAdmissionsCacheKey);
                return cachedAdmissions;
            }

            readVersion = _admissionCacheVersion;
            cacheToken = _admissionCacheTokenSource.Token;
        }

        var admissions = await _admissionRepository.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var response = admissions.Select(AdmissionResponse.FromModel).ToList();

        var cached = false;
        lock (_admissionCacheLock)
        {
            if (_cacheSettings.Enabled &&
                !cacheToken.IsCancellationRequested &&
                _admissionCacheVersion == readVersion)
            {
                _cache.Set(AllAdmissionsCacheKey, response, CreateCacheEntryOptions(cacheToken));
                cached = true;
            }
        }

        if (cached)
        {
            _logger.LogDebug("Cached {Count} admissions under {CacheKey}", response.Count, AllAdmissionsCacheKey);
        }

        return response;
    }

    public async Task<AdmissionResponse?> GetByIdAsync(int admissionId, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetAdmissionCacheKey(admissionId);
        long readVersion;
        CancellationToken cacheToken;
        lock (_admissionCacheLock)
        {
            if (_cacheSettings.Enabled &&
                _cache.TryGetValue(cacheKey, out AdmissionResponse? cachedAdmission) &&
                cachedAdmission is not null)
            {
                _logger.LogDebug("Cache hit for {CacheKey}", cacheKey);
                return cachedAdmission;
            }

            readVersion = _admissionCacheVersion;
            cacheToken = _admissionCacheTokenSource.Token;
        }

        var admission = await _admissionRepository.GetByIdAsync(admissionId, cancellationToken).ConfigureAwait(false);
        if (admission is null)
        {
            return null;
        }

        var response = AdmissionResponse.FromModel(admission);
        var cached = false;
        lock (_admissionCacheLock)
        {
            if (_cacheSettings.Enabled &&
                !cacheToken.IsCancellationRequested &&
                _admissionCacheVersion == readVersion)
            {
                _cache.Set(cacheKey, response, CreateCacheEntryOptions(cacheToken));
                cached = true;
            }
        }

        if (cached)
        {
            _logger.LogDebug("Cached admission {AdmissionId} under {CacheKey}", admissionId, cacheKey);
        }

        return response;
    }

    public async Task<AdmissionResponse> CreateAsync(CreateAdmissionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BumpAdmissionAndSnapshotVersions();
        var created = await _admissionRepository.CreateAsync(
            request.StudentId,
            request.AdmissionDate,
            request.Status?.Trim(),
            cancellationToken).ConfigureAwait(false);

        InvalidateCache(created.AdmissionId);
        return AdmissionResponse.FromModel(created);
    }

    public async Task<AdmissionResponse?> UpdateAsync(int admissionId, UpdateAdmissionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        BumpAdmissionAndSnapshotVersions();
        var updated = await _admissionRepository.UpdateAsync(
            admissionId,
            request.StudentId,
            request.AdmissionDate,
            request.Status.Trim(),
            cancellationToken).ConfigureAwait(false);

        if (updated is null)
        {
            return null;
        }

        InvalidateCache(admissionId);
        return AdmissionResponse.FromModel(updated);
    }

    public async Task<bool> DeleteAsync(int admissionId, CancellationToken cancellationToken = default)
    {
        BumpAdmissionAndSnapshotVersions();
        var deleted = await _admissionRepository.DeleteAsync(admissionId, cancellationToken).ConfigureAwait(false);
        if (!deleted)
        {
            return false;
        }

        InvalidateCache(admissionId);
        return true;
    }

    internal static void BumpAdmissionVersion()
    {
        lock (_admissionCacheLock)
        {
            _admissionCacheVersion++;
        }
    }

    internal static void InvalidateAllAdmissionCaches()
    {
        lock (_admissionCacheLock)
        {
            _admissionCacheVersion++;
            var previous = _admissionCacheTokenSource;
            _admissionCacheTokenSource = new CancellationTokenSource();
            previous.Cancel();
        }
    }

    private static void BumpAdmissionAndSnapshotVersions()
    {
        BumpAdmissionVersion();
        StudentService.BumpSnapshotVersion();
    }

    private static string GetAdmissionCacheKey(int admissionId) => $"admissions:{admissionId}";

    private MemoryCacheEntryOptions CreateCacheEntryOptions(CancellationToken cacheToken) =>
        new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromSeconds(_cacheSettings.AbsoluteExpirationSeconds))
            .SetSlidingExpiration(TimeSpan.FromSeconds(_cacheSettings.SlidingExpirationSeconds))
            .AddExpirationToken(new CancellationChangeToken(cacheToken));

    private void InvalidateCache(int admissionId)
    {
        lock (_admissionCacheLock)
        {
            _admissionCacheVersion++;
            _cache.Remove(AllAdmissionsCacheKey);
            _cache.Remove(GetAdmissionCacheKey(admissionId));
        }

        StudentService.InvalidateSnapshotCache(_cache);
        _logger.LogDebug(
            "Invalidated admission cache entries for list, admission {AdmissionId}, and student-admissions snapshot",
            admissionId);
    }
}
