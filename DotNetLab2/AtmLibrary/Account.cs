using System.Security.Cryptography;
using System.Text;

namespace AtmLibrary;

/// <summary>Картковий рахунок клієнта банку.</summary>
public class Account
{
    /// <summary>Кількість невдалих спроб введення PIN, після якої картка блокується.</summary>
    public const int MaxPinAttempts = 3;

    private readonly string _pinHash;

    public Account(string cardNumber, string ownerName, string pin, decimal initialBalance)
    {
        cardNumber = Normalize(cardNumber);
        if (cardNumber.Length != 16 || !cardNumber.All(char.IsDigit))
            throw new ArgumentException("Номер картки має складатися з 16 цифр.", nameof(cardNumber));
        if (string.IsNullOrWhiteSpace(ownerName))
            throw new ArgumentException("Не вказано власника картки.", nameof(ownerName));
        if (pin.Length != 4 || !pin.All(char.IsDigit))
            throw new ArgumentException("PIN-код має складатися з 4 цифр.", nameof(pin));
        if (initialBalance < 0)
            throw new ArgumentOutOfRangeException(nameof(initialBalance), "Початковий баланс не може бути від'ємним.");

        CardNumber = cardNumber;
        OwnerName = ownerName.Trim();
        _pinHash = HashPin(pin);
        Balance = initialBalance;
    }

    /// <summary>Номер картки (16 цифр без пробілів).</summary>
    public string CardNumber { get; }

    /// <summary>Прізвище та ім'я власника.</summary>
    public string OwnerName { get; }

    /// <summary>Баланс рахунку, грн. Змінюється лише методами класу.</summary>
    public decimal Balance { get; private set; }

    public bool IsBlocked { get; private set; }

    public int FailedPinAttempts { get; private set; }

    /// <summary>Перевіряє PIN-код; після <see cref="MaxPinAttempts"/> невдалих спроб блокує картку.</summary>
    public bool CheckPin(string pin)
    {
        if (IsBlocked)
            return false;

        if (HashPin(pin ?? string.Empty) == _pinHash)
        {
            FailedPinAttempts = 0;
            return true;
        }

        FailedPinAttempts++;
        if (FailedPinAttempts >= MaxPinAttempts)
            IsBlocked = true;
        return false;
    }

    internal void Withdraw(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Сума має бути більшою за нуль.");
        if (amount > Balance)
            throw new InvalidOperationException("Недостатньо коштів на рахунку.");
        Balance -= amount;
    }

    internal void Deposit(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Сума має бути більшою за нуль.");
        Balance += amount;
    }

    /// <summary>Номер картки у форматі 0000 0000 0000 0000.</summary>
    public string FormattedCardNumber =>
        string.Join(" ", Enumerable.Range(0, 4).Select(i => CardNumber.Substring(i * 4, 4)));

    public override string ToString() => $"{FormattedCardNumber} — {OwnerName}";

    /// <summary>Видаляє пробіли та дефіси з номера картки.</summary>
    public static string Normalize(string cardNumber) =>
        new((cardNumber ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());

    /// <summary>Маскує номер картки: **** 1234.</summary>
    public static string Mask(string cardNumber)
    {
        string normalized = Normalize(cardNumber);
        return normalized.Length >= 4 ? $"**** {normalized[^4..]}" : "****";
    }

    private static string HashPin(string pin) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(pin)));
}
