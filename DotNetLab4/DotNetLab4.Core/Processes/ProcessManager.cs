using System.ComponentModel;
using System.Diagnostics;

namespace DotNetLab4.Core.Processes;

/// <summary>
/// Робота з процесами ОС: запуск програм, отримання списку процесів, завершення, зміна пріоритету.
/// Не залежить від інтерфейсу — помилки повідомляються винятками з українським текстом.
/// </summary>
public class ProcessManager
{
    /// <summary>Програми, які можна запустити (назва → ім'я виконуваного файлу).</summary>
    public static IReadOnlyDictionary<string, string> KnownPrograms { get; } = new Dictionary<string, string>
    {
        ["Калькулятор"] = "calc",
        ["Microsoft Word"] = "winword",
        ["Блокнот"] = "notepad",
        ["Paint"] = "mspaint",
        ["Командний рядок"] = "cmd",
        ["Провідник"] = "explorer"
    };

    /// <summary>Запускає програму. Повертає PID запущеного процесу (або null, якщо ОС його не повідомила).</summary>
    /// <exception cref="InvalidOperationException">Програму не знайдено або не вдалося запустити.</exception>
    public int? Start(string fileName, string? arguments = null)
    {
        try
        {
            // UseShellExecute = true — пошук за коротким ім'ям (winword) через реєстр App Paths, як у «Виконати»
            using Process? process = Process.Start(new ProcessStartInfo(fileName)
            {
                UseShellExecute = true,
                Arguments = arguments ?? string.Empty
            });
            return process?.Id;
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException($"Не вдалося запустити «{fileName}»: {ex.Message}", ex);
        }
    }

    /// <summary>Повертає інформацію про всі запущені процеси, відсортовану за назвою.</summary>
    public IReadOnlyList<ProcessInfo> GetProcesses()
    {
        Process[] processes = Process.GetProcesses();
        var result = new List<ProcessInfo>(processes.Length);

        foreach (Process process in processes)
        {
            using (process)
            {
                try
                {
                    result.Add(new ProcessInfo(
                        process.Id,
                        process.ProcessName,
                        process.WorkingSet64 / 1024.0 / 1024.0,
                        TryGet(() => process.StartTime),
                        TryGet(() => process.PriorityClass),
                        TryGet(() => process.Threads.Count) ?? 0,
                        TryGetTitle(process)));
                }
                catch (InvalidOperationException)
                {
                    // Процес завершився, поки ми читали його властивості, — пропускаємо
                }
            }
        }

        result.Sort((a, b) =>
        {
            int byName = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            return byName != 0 ? byName : a.Id.CompareTo(b.Id);
        });
        return result;
    }

    /// <summary>Завершує процес за PID.</summary>
    public void Kill(int processId, bool entireProcessTree = false)
    {
        using Process process = GetProcess(processId);
        try
        {
            process.Kill(entireProcessTree);
            process.WaitForExit(3000);
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException(
                $"Немає доступу для завершення процесу {process.ProcessName} (PID {processId}): {ex.Message}", ex);
        }
        catch (NotSupportedException ex)
        {
            throw new InvalidOperationException($"Процес {processId} не можна завершити: {ex.Message}", ex);
        }
    }

    /// <summary>Змінює пріоритет процесу.</summary>
    public void SetPriority(int processId, ProcessPriorityClass priority)
    {
        using Process process = GetProcess(processId);
        try
        {
            process.PriorityClass = priority;
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException(
                $"Немає доступу для зміни пріоритету процесу {process.ProcessName} (PID {processId}): {ex.Message}", ex);
        }
    }

    /// <summary>Назва пріоритету українською.</summary>
    public static string PriorityToText(ProcessPriorityClass? priority) => priority switch
    {
        ProcessPriorityClass.Idle => "Низький",
        ProcessPriorityClass.BelowNormal => "Нижче середнього",
        ProcessPriorityClass.Normal => "Звичайний",
        ProcessPriorityClass.AboveNormal => "Вище середнього",
        ProcessPriorityClass.High => "Високий",
        ProcessPriorityClass.RealTime => "Реального часу",
        null => "немає доступу",
        _ => priority.ToString()!
    };

    private static Process GetProcess(int processId)
    {
        try
        {
            return Process.GetProcessById(processId);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidOperationException($"Процес з PID {processId} уже завершився.", ex);
        }
    }

    // Читання властивостей, доступ до яких може бути заборонено (системні процеси)
    private static T? TryGet<T>(Func<T> getter) where T : struct
    {
        try
        {
            return getter();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return null;
        }
    }

    private static string? TryGetTitle(Process process)
    {
        try
        {
            return string.IsNullOrEmpty(process.MainWindowTitle) ? null : process.MainWindowTitle;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }
}
