using System.Globalization;

namespace FileEncryptorApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
