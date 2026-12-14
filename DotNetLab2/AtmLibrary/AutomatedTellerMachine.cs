namespace AtmLibrary;

/// <summary>
/// Банкомат. Виконує операції з карткою і сповіщає про них через події.
/// Сам клас нічого не виводить користувачу — це роблять підписані обробники
/// (MessageBox у віконному застосунку, Console.WriteLine у консольному, e-mail тощо).
/// </summary>
public class AutomatedTellerMachine
{
    /// <summary>Мінімальний номінал купюри, яку видає банкомат.</summary>
    public const decimal BanknoteStep = 50m;

    internal AutomatedTellerMachine(Bank bank, string id, string address, decimal cashAmount)
    {
        if (cashAmount < 0)
            throw new ArgumentOutOfRangeException(nameof(cashAmount), "Сума готівки не може бути від'ємною.");
        Bank = bank;
        Id = id;
        Address = address;
        CashAmount = cashAmount;
    }

    // ---------- Події ----------

    /// <summary>Спроба аутентифікації (успішна чи ні — див. <see cref="AccountEventArgs.Success"/>).</summary>
    public event AccountEventHandler? Authenticated;

    /// <summary>Перегляд балансу.</summary>
    public event AccountEventHandler? BalanceChecked;

    /// <summary>Спроба зняття готівки.</summary>
    public event AccountEventHandler? MoneyWithdrawn;

    /// <summary>Спроба поповнення картки.</summary>
    public event AccountEventHandler? MoneyDeposited;

    /// <summary>Спроба переказу на іншу картку.</summary>
    public event AccountEventHandler? MoneyTransferred;

    // ---------- Властивості ----------

    public Bank Bank { get; }

    /// <summary>Ідентифікатор банкомата.</summary>
    public string Id { get; }

    public string Address { get; }

    /// <summary>Сума готівки в касетах банкомата, грн.</summary>
    public decimal CashAmount { get; private set; }

    /// <summary>Картка, з якою зараз працює клієнт (null — сесії немає).</summary>
    public Account? CurrentAccount { get; private set; }

    public bool IsAuthenticated => CurrentAccount is not null;

    // ---------- Операції ----------

    /// <summary>Перевіряє номер картки та PIN-код і починає сесію.</summary>
    public bool Authenticate(string cardNumber, string pin)
    {
        EndSession();
        Account? account = Bank.FindAccount(cardNumber);

        if (account is null)
            return Fail(OnAuthenticated, OperationType.Authentication, cardNumber, "Картку не знайдено.");

        if (account.IsBlocked)
            return Fail(OnAuthenticated, OperationType.Authentication, account.CardNumber,
                "Картку заблоковано. Зверніться до відділення банку.");

        if (!account.CheckPin(pin))
        {
            string message = account.IsBlocked
                ? $"Неправильний PIN-код. Вичерпано {Account.MaxPinAttempts} спроби — картку заблоковано."
                : $"Неправильний PIN-код. Залишилось спроб: {Account.MaxPinAttempts - account.FailedPinAttempts}.";
            return Fail(OnAuthenticated, OperationType.Authentication, account.CardNumber, message);
        }

        CurrentAccount = account;
        OnAuthenticated(new AccountEventArgs(OperationType.Authentication, account.CardNumber, true,
            $"Вітаємо, {account.OwnerName}! Аутентифікацію пройдено.", balanceAfter: account.Balance));
        return true;
    }

    /// <summary>Повертає баланс поточної картки (або null, якщо немає сесії).</summary>
    public decimal? CheckBalance()
    {
        if (CurrentAccount is null)
        {
            Fail(OnBalanceChecked, OperationType.BalanceCheck, string.Empty, "Спочатку вставте картку та введіть PIN.");
            return null;
        }

        decimal balance = CurrentAccount.Balance;
        OnBalanceChecked(new AccountEventArgs(OperationType.BalanceCheck, CurrentAccount.CardNumber, true,
            $"Баланс картки: {balance:N2} грн.", balanceAfter: balance));
        return balance;
    }

    /// <summary>Видає готівку з поточної картки.</summary>
    public bool Withdraw(decimal amount)
    {
        if (CurrentAccount is null)
            return Fail(OnMoneyWithdrawn, OperationType.Withdrawal, string.Empty, "Спочатку вставте картку та введіть PIN.", amount);

        string card = CurrentAccount.CardNumber;
        if (amount <= 0)
            return Fail(OnMoneyWithdrawn, OperationType.Withdrawal, card, "Сума має бути більшою за нуль.", amount);
        if (amount % BanknoteStep != 0)
            return Fail(OnMoneyWithdrawn, OperationType.Withdrawal, card,
                $"Банкомат видає суми, кратні {BanknoteStep:N0} грн.", amount);
        if (amount > CurrentAccount.Balance)
            return Fail(OnMoneyWithdrawn, OperationType.Withdrawal, card,
                $"Недостатньо коштів. Доступно: {CurrentAccount.Balance:N2} грн.", amount);
        if (amount > CashAmount)
            return Fail(OnMoneyWithdrawn, OperationType.Withdrawal, card,
                $"У банкоматі недостатньо готівки (доступно {CashAmount:N0} грн).", amount);

        CurrentAccount.Withdraw(amount);
        CashAmount -= amount;
        OnMoneyWithdrawn(new AccountEventArgs(OperationType.Withdrawal, card, true,
            $"Видано {amount:N2} грн. Залишок: {CurrentAccount.Balance:N2} грн.", amount, CurrentAccount.Balance));
        return true;
    }

    /// <summary>Зараховує готівку на поточну картку.</summary>
    public bool Deposit(decimal amount)
    {
        if (CurrentAccount is null)
            return Fail(OnMoneyDeposited, OperationType.Deposit, string.Empty, "Спочатку вставте картку та введіть PIN.", amount);

        string card = CurrentAccount.CardNumber;
        if (amount <= 0)
            return Fail(OnMoneyDeposited, OperationType.Deposit, card, "Сума має бути більшою за нуль.", amount);
        if (amount != decimal.Truncate(amount))
            return Fail(OnMoneyDeposited, OperationType.Deposit, card, "Банкомат приймає лише цілі гривні (купюри).", amount);

        CurrentAccount.Deposit(amount);
        CashAmount += amount;
        OnMoneyDeposited(new AccountEventArgs(OperationType.Deposit, card, true,
            $"Зараховано {amount:N2} грн. Баланс: {CurrentAccount.Balance:N2} грн.", amount, CurrentAccount.Balance));
        return true;
    }

    /// <summary>Переказує кошти з поточної картки на картку з заданим номером.</summary>
    public bool Transfer(string targetCardNumber, decimal amount)
    {
        if (CurrentAccount is null)
            return Fail(OnMoneyTransferred, OperationType.Transfer, string.Empty, "Спочатку вставте картку та введіть PIN.", amount);

        string card = CurrentAccount.CardNumber;
        Account? target = Bank.FindAccount(targetCardNumber);

        if (target is null)
            return Fail(OnMoneyTransferred, OperationType.Transfer, card, "Картку отримувача не знайдено.", amount, targetCardNumber);
        if (target == CurrentAccount)
            return Fail(OnMoneyTransferred, OperationType.Transfer, card, "Не можна переказати кошти на ту саму картку.", amount, targetCardNumber);
        if (amount <= 0)
            return Fail(OnMoneyTransferred, OperationType.Transfer, card, "Сума має бути більшою за нуль.", amount, targetCardNumber);
        if (amount != decimal.Round(amount, 2))
            return Fail(OnMoneyTransferred, OperationType.Transfer, card, "Сума може містити не більше 2 знаків після коми.", amount, targetCardNumber);
        if (amount > CurrentAccount.Balance)
            return Fail(OnMoneyTransferred, OperationType.Transfer, card,
                $"Недостатньо коштів. Доступно: {CurrentAccount.Balance:N2} грн.", amount, targetCardNumber);

        Bank.Transfer(CurrentAccount, target, amount);
        OnMoneyTransferred(new AccountEventArgs(OperationType.Transfer, card, true,
            $"Переказано {amount:N2} грн на картку {Account.Mask(target.CardNumber)} ({target.OwnerName}). " +
            $"Залишок: {CurrentAccount.Balance:N2} грн.",
            amount, CurrentAccount.Balance, target.CardNumber));
        return true;
    }

    /// <summary>Завершує сесію (повертає картку).</summary>
    public void EndSession() => CurrentAccount = null;

    public override string ToString() => $"Банкомат {Id}, {Address}";

    // ---------- Генерація подій ----------
    // Подію можна викликати лише всередині класу, тому нащадки отримують захищені методи OnXxx.

    protected virtual void OnAuthenticated(AccountEventArgs e) => Authenticated?.Invoke(this, e);

    protected virtual void OnBalanceChecked(AccountEventArgs e) => BalanceChecked?.Invoke(this, e);

    protected virtual void OnMoneyWithdrawn(AccountEventArgs e) => MoneyWithdrawn?.Invoke(this, e);

    protected virtual void OnMoneyDeposited(AccountEventArgs e) => MoneyDeposited?.Invoke(this, e);

    protected virtual void OnMoneyTransferred(AccountEventArgs e) => MoneyTransferred?.Invoke(this, e);

    /// <summary>Генерує подію про невдалу операцію і повертає false.</summary>
    private bool Fail(Action<AccountEventArgs> raise, OperationType operation, string cardNumber, string message,
        decimal amount = 0m, string? targetCardNumber = null)
    {
        raise(new AccountEventArgs(operation, cardNumber, false, message, amount,
            CurrentAccount?.Balance, targetCardNumber));
        return false;
    }
}
