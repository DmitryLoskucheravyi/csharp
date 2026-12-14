namespace DotNetLab4.Core.Encryption;

/// <summary>Результат шифрування/розшифрування файлу.</summary>
public record EncryptionResult(string InputPath, string OutputPath, long OutputSize, TimeSpan Elapsed, bool Encrypted)
{
    public string OutputFileName => Path.GetFileName(OutputPath);

    /// <summary>Розмір у зручних одиницях: Б, КБ, МБ, ГБ.</summary>
    public string OutputSizeText => FormatSize(OutputSize);

    public static string FormatSize(long bytes)
    {
        string[] units = { "Б", "КБ", "МБ", "ГБ", "ТБ" };
        double size = bytes;
        int unit = 0;
        while (size >= 1024 && unit < units.Length - 1)
        {
            size /= 1024;
            unit++;
        }
        return unit == 0 ? $"{bytes} Б" : $"{size:0.##} {units[unit]} ({bytes:N0} Б)";
    }
}
