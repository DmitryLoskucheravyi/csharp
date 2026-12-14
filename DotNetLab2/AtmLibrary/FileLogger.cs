namespace AtmLibrary;

/// <summary>
/// Додатковий обробник подій: журналює всі операції банкомата у текстовий файл.
/// Демонструє, що на одну подію можна підписати кілька незалежних обробників.
/// </summary>
public class FileLogger
{
    private readonly string _path;
    private readonly object _sync = new();

    public FileLogger(string path)
    {
        _path = path;
    }

    public string FilePath => Path.GetFullPath(_path);

    // Метод-обробник з сигнатурою делегата AccountEventHandler
    public void Log(object sender, AccountEventArgs e)
    {
        lock (_sync)
        {
            try
            {
                File.AppendAllText(_path, $"{e} | {sender}{Environment.NewLine}");
            }
            catch (IOException)
            {
                // Журнал не повинен ламати роботу банкомата
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
