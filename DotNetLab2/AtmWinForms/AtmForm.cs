using System.Text;
using AtmLibrary;

namespace AtmWinForms;

/// <summary>Екрани (стани) банкомата.</summary>
internal enum AtmScreen
{
    CardInput,
    PinInput,
    MainMenu,
    AmountInput,
    TargetCardInput,
    Result
}

/// <summary>
/// Вікно, що імітує банкомат: екран з пунктами меню, бічні кнопки, цифрова клавіатура.
/// Уся логіка — в AtmLibrary; форма лише викликає методи банкомата і реагує на його події.
/// </summary>
public class AtmForm : Form
{
    private const int SideButtonsPerColumn = 4;

    private static readonly Color ScreenColor = Color.FromArgb(10, 38, 71);
    private static readonly Color ScreenTextColor = Color.FromArgb(230, 240, 255);
    private static readonly Color AccentColor = Color.FromArgb(255, 214, 102);

    private readonly Bank _bank;
    private readonly AutomatedTellerMachine _atm;
    private readonly EmailNotifier? _email;

    // Елементи керування
    private readonly Label _titleLabel = new();
    private readonly Label _bodyLabel = new();
    private readonly Label _inputLabel = new();
    private readonly Label[] _optionLabels = new Label[SideButtonsPerColumn * 2];
    private readonly Button[] _sideButtons = new Button[SideButtonsPerColumn * 2];
    private readonly Action?[] _sideActions = new Action?[SideButtonsPerColumn * 2];
    private readonly Label _cashTrayLabel = new();
    private readonly CheckBox _messageBoxCheckBox = new();
    private readonly ToolStripStatusLabel _statusLabel = new();

    // Стан сесії
    private AtmScreen _screen;
    private readonly StringBuilder _input = new();
    private string _cardNumber = string.Empty;
    private string _targetCardNumber = string.Empty;
    private OperationType _pendingOperation;
    private AccountEventArgs? _lastEvent;

    public AtmForm()
    {
        _bank = DemoData.CreateBank();
        _atm = _bank.Atms[0];

        BuildLayout();

        // Обробник №1: оновлює екран банкомата (запам'ятовує результат останньої операції)
        SubscribeAll(ShowOnScreen);
        // Обробник №2: виводить повідомлення через MessageBox (можна вимкнути галочкою: -=)
        SubscribeAll(ShowMessageBox);
        // Обробник №3: журнал у файл
        var logger = new FileLogger("atm_log.txt");
        SubscribeAll(logger.Log);
        // Обробник №4: e-mail (якщо задано змінні середовища)
        _email = EmailNotifier.FromEnvironment(msg => BeginInvoke(() => _statusLabel.Text = msg));
        _email?.Subscribe(_atm);

        _statusLabel.Text = (_email is null
            ? "E-mail-сповіщення вимкнено (не задано ATM_SMTP_USER / ATM_SMTP_PASSWORD)."
            : $"E-mail-сповіщення → {_email.Recipient}.") + $"  Журнал: {logger.FilePath}";

        ShowCardInput();
    }

    // ================= Підписка на події =================

    private void SubscribeAll(AccountEventHandler handler)
    {
        _atm.Authenticated += handler;
        _atm.BalanceChecked += handler;
        _atm.MoneyWithdrawn += handler;
        _atm.MoneyDeposited += handler;
        _atm.MoneyTransferred += handler;
    }

    private void UnsubscribeAll(AccountEventHandler handler)
    {
        _atm.Authenticated -= handler;
        _atm.BalanceChecked -= handler;
        _atm.MoneyWithdrawn -= handler;
        _atm.MoneyDeposited -= handler;
        _atm.MoneyTransferred -= handler;
    }

    private void ShowOnScreen(object sender, AccountEventArgs e) => _lastEvent = e;

    private void ShowMessageBox(object sender, AccountEventArgs e)
    {
        MessageBox.Show(this, e.Message,
            $"{AccountEventArgs.OperationName(e.Operation)} — {(e.Success ? "успішно" : "відмова")}",
            MessageBoxButtons.OK,
            e.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private void MessageBoxCheckBox_CheckedChanged(object? sender, EventArgs e)
    {
        if (_messageBoxCheckBox.Checked)
            SubscribeAll(ShowMessageBox);
        else
            UnsubscribeAll(ShowMessageBox);
    }

    // ================= Екрани =================

    private void ShowCardInput(string? message = null)
    {
        _atm.EndSession();
        SetScreen(AtmScreen.CardInput, "Вітаємо! Вставте картку",
            message ?? "Введіть номер картки (16 цифр) на клавіатурі\nі натисніть «Введення».");
        SetOption(7, "Демо-картки", ShowDemoCards);
    }

    private void ShowPinInput(string? message = null)
    {
        SetScreen(AtmScreen.PinInput, "Введіть PIN-код",
            message ?? $"Картка {Account.Mask(_cardNumber)}\nВведіть 4 цифри PIN-коду і натисніть «Введення».");
        SetOption(7, "Скасувати", () => ShowCardInput());
    }

    private void ShowMainMenu(string? message = null)
    {
        string owner = _atm.CurrentAccount?.OwnerName ?? string.Empty;
        SetScreen(AtmScreen.MainMenu, "Оберіть операцію", message ?? $"{owner}\nкартка {Account.Mask(_cardNumber)}");
        SetOption(0, "Баланс", CheckBalance);
        SetOption(1, "Зняти готівку", () => ShowAmountInput(OperationType.Withdrawal));
        SetOption(2, "Поповнити картку", () => ShowAmountInput(OperationType.Deposit));
        SetOption(4, "Переказ", ShowTargetCardInput);
        SetOption(7, "Завершити", () => ShowCardInput("Дякуємо! Заберіть картку."));
    }

    private void ShowAmountInput(OperationType operation)
    {
        _pendingOperation = operation;
        string title = operation switch
        {
            OperationType.Withdrawal => "Зняття готівки",
            OperationType.Deposit => "Поповнення картки",
            _ => "Сума переказу"
        };
        string hint = operation == OperationType.Withdrawal
            ? $"Оберіть суму або введіть іншу (кратну {AutomatedTellerMachine.BanknoteStep:N0} грн)"
            : "Оберіть суму або введіть іншу";
        if (operation == OperationType.Transfer)
            hint += $"\nОтримувач: {Account.Mask(_targetCardNumber)}";

        SetScreen(AtmScreen.AmountInput, title, hint);
        decimal[] quick = { 100, 200, 500, 1000, 2000, 5000 };
        int[] slots = { 0, 1, 2, 3, 4, 5 };
        for (int i = 0; i < quick.Length; i++)
        {
            decimal amount = quick[i];
            SetOption(slots[i], $"{amount:N0} грн", () => ExecuteAmountOperation(amount));
        }
        SetOption(7, "Назад", () => ShowMainMenu());
    }

    private void ShowTargetCardInput()
    {
        SetScreen(AtmScreen.TargetCardInput, "Переказ на картку",
            "Введіть номер картки отримувача (16 цифр)\nі натисніть «Введення».");
        SetOption(7, "Назад", () => ShowMainMenu());
    }

    private void ShowResult()
    {
        bool success = _lastEvent?.Success == true;
        SetScreen(AtmScreen.Result, success ? "Операцію виконано" : "Операцію відхилено",
            _lastEvent?.Message ?? string.Empty);
        _titleLabel.ForeColor = success ? Color.LightGreen : Color.LightCoral;
        SetOption(6, "Інша операція", () => ShowMainMenu());
        SetOption(7, "Завершити", () => ShowCardInput("Дякуємо! Заберіть картку."));
    }

    private void SetScreen(AtmScreen screen, string title, string body)
    {
        _screen = screen;
        _input.Clear();
        _titleLabel.Text = title;
        _titleLabel.ForeColor = AccentColor;
        _bodyLabel.Text = body;
        for (int i = 0; i < _optionLabels.Length; i++)
        {
            _optionLabels[i].Text = string.Empty;
            _sideActions[i] = null;
        }
        UpdateInputLabel();
    }

    private void SetOption(int slot, string text, Action action)
    {
        bool isLeft = slot < SideButtonsPerColumn;
        _optionLabels[slot].Text = isLeft ? $"◄ {text}" : $"{text} ►";
        _sideActions[slot] = action;
    }

    // ================= Операції =================

    private void CheckBalance()
    {
        _atm.CheckBalance();
        ShowResult();
    }

    private void ExecuteAmountOperation(decimal amount)
    {
        _cashTrayLabel.Text = "Лоток видачі готівки";
        bool ok = _pendingOperation switch
        {
            OperationType.Withdrawal => _atm.Withdraw(amount),
            OperationType.Deposit => _atm.Deposit(amount),
            OperationType.Transfer => _atm.Transfer(_targetCardNumber, amount),
            _ => false
        };

        if (ok && _pendingOperation == OperationType.Withdrawal)
            _cashTrayLabel.Text = $"💵 Заберіть готівку: {amount:N0} грн";
        ShowResult();
    }

    private void Authenticate()
    {
        if (_atm.Authenticate(_cardNumber, _input.ToString()))
        {
            ShowMainMenu();
            return;
        }

        Account? account = _bank.FindAccount(_cardNumber);
        if (account is null || account.IsBlocked)
            ShowCardInput(_lastEvent?.Message);
        else
            ShowPinInput(_lastEvent?.Message);
    }

    private void ShowDemoCards()
    {
        var text = new StringBuilder("Демонстраційні картки:\n\n");
        string[] pins = { "1111", "2222", "3333", "4444" };
        for (int i = 0; i < _bank.Accounts.Count; i++)
            text.AppendLine($"{_bank.Accounts[i]}   PIN: {(i < pins.Length ? pins[i] : "?")}");
        MessageBox.Show(this, text.ToString(), "Тестові дані", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ================= Клавіатура =================

    private void DigitPressed(char digit)
    {
        int maxLength = _screen switch
        {
            AtmScreen.CardInput or AtmScreen.TargetCardInput => 16,
            AtmScreen.PinInput => 4,
            AtmScreen.AmountInput => 7,
            _ => 0
        };
        if (_input.Length >= maxLength)
            return;
        if (_screen == AtmScreen.AmountInput && _input.Length == 0 && digit == '0')
            return;

        _input.Append(digit);
        UpdateInputLabel();
    }

    private void ClearPressed()
    {
        if (_input.Length > 0)
            _input.Length--;
        UpdateInputLabel();
    }

    private void CancelPressed()
    {
        switch (_screen)
        {
            case AtmScreen.CardInput:
                _input.Clear();
                UpdateInputLabel();
                break;
            case AtmScreen.PinInput:
                ShowCardInput();
                break;
            case AtmScreen.MainMenu:
                ShowCardInput("Операцію скасовано. Заберіть картку.");
                break;
            default:
                ShowMainMenu();
                break;
        }
    }

    private void EnterPressed()
    {
        string value = _input.ToString();
        switch (_screen)
        {
            case AtmScreen.CardInput when value.Length == 16:
                _cardNumber = value;
                ShowPinInput();
                break;
            case AtmScreen.PinInput when value.Length == 4:
                Authenticate();
                break;
            case AtmScreen.TargetCardInput when value.Length == 16:
                _targetCardNumber = value;
                ShowAmountInput(OperationType.Transfer);
                break;
            case AtmScreen.AmountInput when value.Length > 0:
                ExecuteAmountOperation(decimal.Parse(value));
                break;
            case AtmScreen.Result:
                ShowMainMenu();
                break;
            default:
                System.Media.SystemSounds.Beep.Play();
                break;
        }
    }

    private void UpdateInputLabel()
    {
        string value = _input.ToString();
        _inputLabel.Text = _screen switch
        {
            AtmScreen.CardInput or AtmScreen.TargetCardInput => FormatCard(value),
            AtmScreen.PinInput => new string('●', value.Length) + new string('_', 4 - value.Length),
            AtmScreen.AmountInput => value.Length > 0 ? $"{value} грн" : "____ грн",
            _ => string.Empty
        };
    }

    private static string FormatCard(string digits)
    {
        string padded = digits.PadRight(16, '_');
        return $"{padded[..4]} {padded[4..8]} {padded[8..12]} {padded[12..]}";
    }

    // Фізична клавіатура: цифри, Backspace, Enter, Esc
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case >= Keys.D0 and <= Keys.D9:
                DigitPressed((char)('0' + (keyData - Keys.D0)));
                return true;
            case >= Keys.NumPad0 and <= Keys.NumPad9:
                DigitPressed((char)('0' + (keyData - Keys.NumPad0)));
                return true;
            case Keys.Back:
                ClearPressed();
                return true;
            case Keys.Enter:
                EnterPressed();
                return true;
            case Keys.Escape:
                CancelPressed();
                return true;
            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    // ================= Побудова інтерфейсу =================

    private void BuildLayout()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = $"Банкомат «{_bank.Name}» — {_atm.Id}";
        ClientSize = new Size(820, 760);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(96, 108, 118);
        Font = new Font("Segoe UI", 10F);

        var header = new Label
        {
            Text = $"{_bank.Name}   •   {_atm.Id}\n{_atm.Address}",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(20, 8),
            Size = new Size(780, 46)
        };
        Controls.Add(header);

        // ---- Екран ----
        var screen = new Panel
        {
            Location = new Point(110, 60),
            Size = new Size(600, 340),
            BackColor = ScreenColor,
            BorderStyle = BorderStyle.Fixed3D
        };
        Controls.Add(screen);

        _titleLabel.SetBounds(0, 8, 596, 36);
        _titleLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
        _titleLabel.TextAlign = ContentAlignment.MiddleCenter;
        screen.Controls.Add(_titleLabel);

        _bodyLabel.SetBounds(150, 60, 296, 170);
        _bodyLabel.Font = new Font("Segoe UI", 11F);
        _bodyLabel.ForeColor = ScreenTextColor;
        _bodyLabel.TextAlign = ContentAlignment.MiddleCenter;
        screen.Controls.Add(_bodyLabel);

        _inputLabel.SetBounds(150, 250, 296, 44);
        _inputLabel.Font = new Font("Consolas", 18F, FontStyle.Bold);
        _inputLabel.ForeColor = Color.White;
        _inputLabel.TextAlign = ContentAlignment.MiddleCenter;
        screen.Controls.Add(_inputLabel);

        // ---- Пункти меню на екрані + бічні кнопки ----
        int[] rowsY = { 60, 125, 190, 255 };
        for (int i = 0; i < _optionLabels.Length; i++)
        {
            bool isLeft = i < SideButtonsPerColumn;
            int row = i % SideButtonsPerColumn;
            int slot = i;

            _optionLabels[i] = new Label
            {
                Bounds = new Rectangle(isLeft ? 6 : 446, rowsY[row], 144, 40),
                ForeColor = AccentColor,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = isLeft ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleRight
            };
            screen.Controls.Add(_optionLabels[i]);

            _sideButtons[i] = new Button
            {
                Bounds = new Rectangle(isLeft ? 40 : 720, screen.Top + rowsY[row] + 2, 60, 36),
                BackColor = Color.Silver,
                FlatStyle = FlatStyle.Flat,
                TabStop = false,
                Text = isLeft ? "►" : "◄"
            };
            _sideButtons[i].Click += (_, _) => _sideActions[slot]?.Invoke();
            Controls.Add(_sideButtons[i]);
        }

        // ---- Цифрова клавіатура ----
        var keypad = new Panel
        {
            Location = new Point(160, 420),
            Size = new Size(470, 260),
            BackColor = Color.FromArgb(70, 78, 86)
        };
        Controls.Add(keypad);

        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "", "0", "" };
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i].Length == 0)
                continue;
            char digit = keys[i][0];
            var key = CreateKeyButton(keys[i], Color.Gainsboro, Color.Black);
            key.Bounds = new Rectangle(12 + (i % 3) * 92, 10 + (i / 3) * 61, 84, 53);
            key.Click += (_, _) => DigitPressed(digit);
            keypad.Controls.Add(key);
        }

        var cancel = CreateKeyButton("Скасувати", Color.FromArgb(200, 40, 40), Color.White);
        cancel.Bounds = new Rectangle(300, 10, 158, 53);
        cancel.Click += (_, _) => CancelPressed();
        keypad.Controls.Add(cancel);

        var clear = CreateKeyButton("Виправити", Color.FromArgb(240, 200, 40), Color.Black);
        clear.Bounds = new Rectangle(300, 71, 158, 53);
        clear.Click += (_, _) => ClearPressed();
        keypad.Controls.Add(clear);

        var enter = CreateKeyButton("Введення", Color.FromArgb(40, 160, 70), Color.White);
        enter.Bounds = new Rectangle(300, 132, 158, 53);
        enter.Click += (_, _) => EnterPressed();
        keypad.Controls.Add(enter);

        // ---- Лоток для готівки ----
        _cashTrayLabel.Text = "Лоток видачі готівки";
        _cashTrayLabel.Bounds = new Rectangle(300, 193, 158, 53);
        _cashTrayLabel.BackColor = Color.FromArgb(30, 30, 30);
        _cashTrayLabel.ForeColor = Color.LightGreen;
        _cashTrayLabel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _cashTrayLabel.TextAlign = ContentAlignment.MiddleCenter;
        keypad.Controls.Add(_cashTrayLabel);

        // ---- Налаштування обробників ----
        _messageBoxCheckBox.Text = "Показувати повідомлення (MessageBox)";
        _messageBoxCheckBox.Checked = true;
        _messageBoxCheckBox.ForeColor = Color.White;
        _messageBoxCheckBox.AutoSize = true;
        _messageBoxCheckBox.TabStop = false;
        _messageBoxCheckBox.Location = new Point(160, 690);
        _messageBoxCheckBox.CheckedChanged += MessageBoxCheckBox_CheckedChanged;
        Controls.Add(_messageBoxCheckBox);

        var statusStrip = new StatusStrip();
        _statusLabel.Spring = true;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusStrip.Items.Add(_statusLabel);
        Controls.Add(statusStrip);

        ResumeLayout(false);
        PerformLayout();
    }

    private static Button CreateKeyButton(string text, Color back, Color fore) => new()
    {
        Text = text,
        BackColor = back,
        ForeColor = fore,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 14F, FontStyle.Bold),
        TabStop = false
    };
}
