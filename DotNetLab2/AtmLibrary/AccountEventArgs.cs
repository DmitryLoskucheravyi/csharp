namespace AtmLibrary;

/// <summary>Тип операції банкомата.</summary>
public enum OperationType
{
    Authentication,
    BalanceCheck,
    Withdrawal,
    Deposit,
    Transfer
}

/// <summary>
/// Власний тип делегата для обробників подій банкомата.
/// Сигнатура відповідає стандартному шаблону .NET: (object sender, TEventArgs e).
/// </summary>
public delegate void AccountEventHandler(object sender, AccountEventArgs e);

/// <summary>Дані, що передаються обробникам подій банкомата.</summary>
public class AccountEventArgs : EventArgs
{
    public AccountEventArgs(OperationType operation, string cardNumber, bool success, string message,
        decimal amount = 0m, decimal? balanceAfter = null, string? targetCardNumber = null)
    {
        Operation = operation;
        CardNumber = cardNumber;
        Success = success;
        Message = message;
        Amount = amount;
        BalanceAfter = balanceAfter;
        TargetCardNumber = targetCardNumber;
        Time = DateTime.Now;
    }

    public OperationType Operation { get; }

    /// <summary>Номер картки, з якою виконується операція.</summary>
    public string CardNumber { get; }

    /// <summary>Чи успішно виконано операцію.</summary>
    public bool Success { get; }

    /// <summary>Текст повідомлення для користувача.</summary>
    public string Message { get; }

    public decimal Amount { get; }

    /// <summary>Баланс картки після операції (якщо відомий).</summary>
    public decimal? BalanceAfter { get; }

    /// <summary>Номер картки-отримувача (для переказу).</summary>
    public string? TargetCardNumber { get; }

    public DateTime Time { get; }

    /// <summary>Номер картки у вигляді **** 1234.</summary>
    public string MaskedCardNumber => Account.Mask(CardNumber);

    public override string ToString() =>
        $"[{Time:dd.MM.yyyy HH:mm:ss}] {OperationName(Operation)} | картка {MaskedCardNumber} | " +
        $"{(Success ? "УСПІХ" : "ВІДМОВА")} | {Message}";

    public static string OperationName(OperationType operation) => operation switch
    {
        OperationType.Authentication => "Аутентифікація",
        OperationType.BalanceCheck => "Перегляд балансу",
        OperationType.Withdrawal => "Зняття коштів",
        OperationType.Deposit => "Поповнення",
        OperationType.Transfer => "Переказ",
        _ => operation.ToString()
    };
}
