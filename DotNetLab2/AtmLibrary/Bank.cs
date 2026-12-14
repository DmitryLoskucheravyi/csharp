namespace AtmLibrary;

/// <summary>Банк: зберігає рахунки клієнтів та мережу банкоматів.</summary>
public class Bank
{
    private readonly List<Account> _accounts = new();
    private readonly List<AutomatedTellerMachine> _atms = new();

    public Bank(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Назва банку не може бути порожньою.", nameof(name));
        Name = name;
    }

    public string Name { get; }

    public IReadOnlyList<Account> Accounts => _accounts;

    public IReadOnlyList<AutomatedTellerMachine> Atms => _atms;

    public void AddAccount(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (FindAccount(account.CardNumber) is not null)
            throw new InvalidOperationException($"Картка {account.FormattedCardNumber} уже існує.");
        _accounts.Add(account);
    }

    /// <summary>Створює банкомат, що належить цьому банку.</summary>
    public AutomatedTellerMachine AddAtm(string id, string address, decimal cashAmount)
    {
        var atm = new AutomatedTellerMachine(this, id, address, cashAmount);
        _atms.Add(atm);
        return atm;
    }

    /// <summary>Шукає рахунок за номером картки (пробіли ігноруються).</summary>
    public Account? FindAccount(string cardNumber)
    {
        string normalized = Account.Normalize(cardNumber);
        return _accounts.FirstOrDefault(a => a.CardNumber == normalized);
    }

    /// <summary>Переказ коштів між двома рахунками банку.</summary>
    internal void Transfer(Account from, Account to, decimal amount)
    {
        from.Withdraw(amount);
        to.Deposit(amount);
    }

    public override string ToString() => Name;
}
