using System.Net;
using System.Net.Mail;

namespace AtmLibrary;

/// <summary>
/// Обробник подій банкомата, що надсилає повідомлення на e-mail через SMTP.
/// Облікові дані читаються зі змінних середовища, щоб пароль не потрапив у код і в git:
/// ATM_SMTP_USER — адреса Gmail відправника, ATM_SMTP_PASSWORD — пароль застосунку Google,
/// ATM_NOTIFY_TO — адреса отримувача (необов'язково, за замовчуванням — відправник).
/// </summary>
public class EmailNotifier
{
    private readonly string _user;
    private readonly string _password;
    private readonly string _to;
    private readonly Action<string>? _onError;

    public EmailNotifier(string user, string password, string to, Action<string>? onError = null)
    {
        _user = user;
        _password = password;
        _to = to;
        _onError = onError;
    }

    /// <summary>Створює сповіщувач зі змінних середовища або повертає null, якщо їх не задано.</summary>
    public static EmailNotifier? FromEnvironment(Action<string>? onError = null)
    {
        string? user = Environment.GetEnvironmentVariable("ATM_SMTP_USER");
        string? password = Environment.GetEnvironmentVariable("ATM_SMTP_PASSWORD");
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
            return null;

        string to = Environment.GetEnvironmentVariable("ATM_NOTIFY_TO") is { Length: > 0 } t ? t : user;
        return new EmailNotifier(user, password, to, onError);
    }

    public string Recipient => _to;

    /// <summary>Підписує сповіщувач на всі події банкомата.</summary>
    public void Subscribe(AutomatedTellerMachine atm)
    {
        atm.Authenticated += OnAtmEvent;
        atm.BalanceChecked += OnAtmEvent;
        atm.MoneyWithdrawn += OnAtmEvent;
        atm.MoneyDeposited += OnAtmEvent;
        atm.MoneyTransferred += OnAtmEvent;
    }

    /// <summary>Відписує сповіщувач від подій банкомата.</summary>
    public void Unsubscribe(AutomatedTellerMachine atm)
    {
        atm.Authenticated -= OnAtmEvent;
        atm.BalanceChecked -= OnAtmEvent;
        atm.MoneyWithdrawn -= OnAtmEvent;
        atm.MoneyDeposited -= OnAtmEvent;
        atm.MoneyTransferred -= OnAtmEvent;
    }

    // Метод-обробник: його сигнатура збігається з делегатом AccountEventHandler
    private void OnAtmEvent(object sender, AccountEventArgs e)
    {
        string subject = $"Банкомат: {AccountEventArgs.OperationName(e.Operation)} — {(e.Success ? "успішно" : "відмова")}";
        string body = $"{e.Message}\n\nКартка: {e.MaskedCardNumber}\nЧас: {e.Time:dd.MM.yyyy HH:mm:ss}\n{sender}";

        // Надсилання у фоні, щоб не блокувати інтерфейс
        _ = SendAsync(subject, body);
    }

    private async Task SendAsync(string subject, string body)
    {
        try
        {
            using var smtpClient = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_user, _password),
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };
            using var message = new MailMessage(_user, _to, subject, body);
            await smtpClient.SendMailAsync(message).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException)
        {
            _onError?.Invoke($"Не вдалося надіслати e-mail: {ex.Message}");
        }
    }
}
