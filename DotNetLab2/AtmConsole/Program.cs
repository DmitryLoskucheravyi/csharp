using System.Globalization;
using System.Text;
using AtmLibrary;

namespace AtmConsole;

internal static class Program
{
    private static AutomatedTellerMachine _atm = null!;
    private static AccountEventHandler? _logHandler;
    private static bool _logEnabled;

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");

        Bank bank = DemoData.CreateBank();
        _atm = bank.Atms[0];

        SubscribeHandlers(bank);

        Console.WriteLine($"=== {bank.Name} | {_atm} ===");
        PrintDemoCards(bank);

        while (true)
        {
            if (!_atm.IsAuthenticated)
            {
                if (!LoginMenu())
                    break;
            }
            else if (!MainMenu())
            {
                _atm.EndSession();
                Console.WriteLine("Сесію завершено. Заберіть картку.\n");
            }
        }

        Console.WriteLine("До побачення!");
    }

    // ---------- Підписка на події ----------

    private static void SubscribeHandlers(Bank bank)
    {
        // 1) Іменований метод — однаковий обробник для всіх подій
        _atm.Authenticated += PrintToConsole;
        _atm.BalanceChecked += PrintToConsole;
        _atm.MoneyWithdrawn += PrintToConsole;
        _atm.MoneyDeposited += PrintToConsole;
        _atm.MoneyTransferred += PrintToConsole;

        // 2) Лямбда-вираз — ще один обробник на ту саму подію (multicast-делегат)
        _atm.MoneyWithdrawn += (sender, e) =>
        {
            if (e.Success)
                Console.WriteLine($"   (банкомат: у касетах залишилось {((AutomatedTellerMachine)sender).CashAmount:N0} грн)");
        };

        // 3) Анонімний метод — попередження про блокування картки
        _atm.Authenticated += delegate (object sender, AccountEventArgs e)
        {
            if (!e.Success && bank.FindAccount(e.CardNumber)?.IsBlocked == true)
                Console.WriteLine("   (!) Картку заблоковано — зверніться до відділення банку.");
        };

        // 4) Обробник іншого класу — журнал у файл
        var logger = new FileLogger("atm_log.txt");
        _logHandler = logger.Log;
        ToggleFileLog();
        Console.WriteLine($"Журнал операцій: {logger.FilePath}");

        // 5) E-mail-сповіщення (лише якщо задано змінні середовища)
        EmailNotifier? email = EmailNotifier.FromEnvironment(msg => WriteColored(msg, ConsoleColor.DarkYellow));
        if (email is not null)
        {
            email.Subscribe(_atm);
            Console.WriteLine($"E-mail-сповіщення увімкнено: {email.Recipient}");
        }
        else
        {
            Console.WriteLine("E-mail-сповіщення вимкнено (не задано ATM_SMTP_USER / ATM_SMTP_PASSWORD).");
        }
    }

    /// <summary>Підписує або відписує обробник-журнал від усіх подій банкомата.</summary>
    private static void ToggleFileLog()
    {
        if (_logHandler is null)
            return;

        if (_logEnabled)
        {
            _atm.Authenticated -= _logHandler;
            _atm.BalanceChecked -= _logHandler;
            _atm.MoneyWithdrawn -= _logHandler;
            _atm.MoneyDeposited -= _logHandler;
            _atm.MoneyTransferred -= _logHandler;
        }
        else
        {
            _atm.Authenticated += _logHandler;
            _atm.BalanceChecked += _logHandler;
            _atm.MoneyWithdrawn += _logHandler;
            _atm.MoneyDeposited += _logHandler;
            _atm.MoneyTransferred += _logHandler;
        }

        _logEnabled = !_logEnabled;
    }

    // Обробник з сигнатурою делегата AccountEventHandler — вивід у консоль
    private static void PrintToConsole(object sender, AccountEventArgs e)
    {
        WriteColored($">> [{AccountEventArgs.OperationName(e.Operation)}] {e.Message}",
            e.Success ? ConsoleColor.Green : ConsoleColor.Red);
    }

    // ---------- Меню ----------

    private static bool LoginMenu()
    {
        Console.WriteLine();
        Console.WriteLine("1 — Вставити картку (ввести номер і PIN)");
        Console.WriteLine("0 — Вийти з програми");
        switch (ReadLine("Ваш вибір: "))
        {
            case "1":
                string card = ReadLine("Номер картки: ");
                string pin = ReadPin("PIN-код: ");
                _atm.Authenticate(card, pin);
                return true;
            case "0":
                return false;
            default:
                Console.WriteLine("Невідомий пункт меню.");
                return true;
        }
    }

    /// <returns>false — клієнт завершує сесію.</returns>
    private static bool MainMenu()
    {
        Console.WriteLine();
        Console.WriteLine($"--- Головне меню ({_atm.CurrentAccount!.OwnerName}) ---");
        Console.WriteLine("1 — Переглянути баланс");
        Console.WriteLine("2 — Зняти готівку");
        Console.WriteLine("3 — Поповнити картку");
        Console.WriteLine("4 — Переказати кошти на іншу картку");
        Console.WriteLine($"5 — {(_logEnabled ? "Вимкнути" : "Увімкнути")} журнал операцій у файл");
        Console.WriteLine("0 — Завершити роботу з карткою");

        switch (ReadLine("Ваш вибір: "))
        {
            case "1":
                _atm.CheckBalance();
                break;
            case "2":
                if (ReadAmount($"Сума (кратна {AutomatedTellerMachine.BanknoteStep:N0} грн): ") is decimal w)
                    _atm.Withdraw(w);
                break;
            case "3":
                if (ReadAmount("Сума поповнення, грн: ") is decimal d)
                    _atm.Deposit(d);
                break;
            case "4":
                string target = ReadLine("Номер картки отримувача: ");
                if (ReadAmount("Сума переказу, грн: ") is decimal t)
                    _atm.Transfer(target, t);
                break;
            case "5":
                ToggleFileLog();
                Console.WriteLine(_logEnabled ? "Журнал увімкнено (+=)." : "Журнал вимкнено (-=).");
                break;
            case "0":
                return false;
            default:
                Console.WriteLine("Невідомий пункт меню.");
                break;
        }

        return true;
    }

    // ---------- Допоміжні методи вводу/виводу ----------

    private static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? "0";
    }

    private static decimal? ReadAmount(string prompt)
    {
        string text = ReadLine(prompt).Replace(',', '.');
        if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
            return amount;

        WriteColored("Некоректна сума.", ConsoleColor.Red);
        return null;
    }

    /// <summary>Читає PIN, показуючи замість цифр зірочки.</summary>
    private static string ReadPin(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
            return Console.ReadLine() ?? string.Empty;

        var pin = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;
            if (key.Key == ConsoleKey.Backspace && pin.Length > 0)
            {
                pin.Length--;
                Console.Write("\b \b");
            }
            else if (char.IsDigit(key.KeyChar) && pin.Length < 4)
            {
                pin.Append(key.KeyChar);
                Console.Write('*');
            }
        }

        Console.WriteLine();
        return pin.ToString();
    }

    private static void PrintDemoCards(Bank bank)
    {
        Console.WriteLine("Демо-картки (PIN: 1111, 2222, 3333, 4444 відповідно):");
        foreach (Account account in bank.Accounts)
            Console.WriteLine($"  {account}");
    }

    private static void WriteColored(string text, ConsoleColor color)
    {
        ConsoleColor old = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ForegroundColor = old;
    }
}
