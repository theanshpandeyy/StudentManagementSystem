using System.ComponentModel.DataAnnotations;

namespace StudentManagementAPI.Options;

/// <summary>
/// Strongly typed configuration options for in-memory caching behavior.
/// </summary>
public sealed class CacheSettings
{
    public const string SectionName = "CacheSettings";

    public bool Enabled { get; set; } = true;

    [Range(1, 86400)]
    public int AbsoluteExpirationSeconds { get; set; } = 300;

    [Range(1, 86400)]
    public int SlidingExpirationSeconds { get; set; } = 60;
}
