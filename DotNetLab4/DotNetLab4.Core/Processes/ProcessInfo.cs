using System.Diagnostics;

namespace DotNetLab4.Core.Processes;

/// <summary>
/// Знімок інформації про процес. Поля, до яких немає доступу (системні процеси), мають значення null.
/// </summary>
public record ProcessInfo(
    int Id,
    string Name,
    double MemoryMb,
    DateTime? StartTime,
    ProcessPriorityClass? Priority,
    int ThreadCount,
    string? WindowTitle);
