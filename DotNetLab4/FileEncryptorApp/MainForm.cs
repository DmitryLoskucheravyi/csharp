using System.ComponentModel;
using System.Security.Cryptography;
using DotNetLab4.Core.Encryption;

namespace FileEncryptorApp;

/// <summary>
/// Вікно програми шифрування. Довга операція виконується у фоновому потоці BackgroundWorker,
/// тому інтерфейс не «підвисає». Сам алгоритм — у класі FileEncryptor бібліотеки DotNetLab4.Core.
/// </summary>
public class MainForm : Form
{
    private readonly FileEncryptor _encryptor = new();
    private readonly BackgroundWorker _worker = new() { WorkerReportsProgress = true, WorkerSupportsCancellation = true };
    private readonly System.Windows.Forms.Timer _elapsedTimer = new() { Interval = 100 };
    private CancellationTokenSource? _cancellation;
    private DateTime _startTime;

    private readonly TextBox _fileTextBox = new();
    private readonly Button _browseButton = new();
    private readonly TextBox _keyTextBox = new();
    private readonly CheckBox _showKeyCheckBox = new();
    private readonly Button _encryptButton = new();
    private readonly Button _decryptButton = new();
    private readonly Button _cancelButton = new();
    private readonly ProgressBar _progressBar = new();
    private readonly Label _percentLabel = new();
    private readonly Label _elapsedLabel = new();
    private readonly Label _statusLabel = new();

    /// <summary>Параметри завдання, що передаються у фоновий потік.</summary>
    private sealed record EncryptionJob(bool Encrypt, string InputPath, string OutputPath, string Key, CancellationToken Token);

    public MainForm()
    {
        BuildLayout();

        _worker.DoWork += Worker_DoWork;
        _worker.ProgressChanged += Worker_ProgressChanged;
        _worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
        _elapsedTimer.Tick += (_, _) => UpdateElapsed();

        _browseButton.Click += BrowseButton_Click;
        _encryptButton.Click += (_, _) => Start(encrypt: true);
        _decryptButton.Click += (_, _) => Start(encrypt: false);
        _cancelButton.Click += CancelButton_Click;
        _showKeyCheckBox.CheckedChanged += (_, _) => _keyTextBox.UseSystemPasswordChar = !_showKeyCheckBox.Checked;
        FormClosing += MainForm_FormClosing;
    }

    // ================= Запуск операції =================

    private void BrowseButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Виберіть файл для шифрування або розшифрування",
            Filter = "Усі файли (*.*)|*.*|Зашифровані файли (*.enc)|*.enc"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _fileTextBox.Text = dialog.FileName;
    }

    private void Start(bool encrypt)
    {
        string input = _fileTextBox.Text.Trim();
        if (!File.Exists(input))
        {
            ShowError("Виберіть існуючий файл.");
            return;
        }
        if (_keyTextBox.Text.Length == 0)
        {
            ShowError("Введіть ключ шифрування.");
            _keyTextBox.Focus();
            return;
        }

        string? output = AskOutputPath(input, encrypt);
        if (output is null)
            return;

        _cancellation = new CancellationTokenSource();
        var job = new EncryptionJob(encrypt, input, output, _keyTextBox.Text, _cancellation.Token);

        SetRunning(true);
        _progressBar.Value = 0;
        _percentLabel.Text = "0 %";
        _statusLabel.Text = encrypt ? "Шифрування…" : "Розшифрування…";
        _startTime = DateTime.Now;
        _elapsedTimer.Start();

        _worker.RunWorkerAsync(job); // DoWork виконується в потоці з пулу потоків
    }

    private string? AskOutputPath(string input, bool encrypt)
    {
        string fileName = Path.GetFileName(input);
        string suggested = encrypt
            ? fileName + ".enc"
            : fileName.EndsWith(".enc", StringComparison.OrdinalIgnoreCase) ? fileName[..^4] : "decrypted_" + fileName;

        using var dialog = new SaveFileDialog
        {
            Title = encrypt ? "Зберегти зашифрований файл як" : "Зберегти розшифрований файл як",
            InitialDirectory = Path.GetDirectoryName(input),
            FileName = suggested,
            Filter = "Усі файли (*.*)|*.*",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return null;

        if (string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(input), StringComparison.OrdinalIgnoreCase))
        {
            ShowError("Не можна зберегти результат у той самий файл.");
            return null;
        }
        return dialog.FileName;
    }

    private void CancelButton_Click(object? sender, EventArgs e)
    {
        if (!_worker.IsBusy)
            return;
        _worker.CancelAsync();
        _cancellation?.Cancel();
        _statusLabel.Text = "Скасування…";
    }

    // ================= Обробники BackgroundWorker =================

    // Виконується у ФОНОВОМУ потоці: тут не можна звертатись до елементів форми
    private void Worker_DoWork(object? sender, DoWorkEventArgs e)
    {
        var job = (EncryptionJob)e.Argument!;
        var worker = (BackgroundWorker)sender!;
        try
        {
            e.Result = job.Encrypt
                ? _encryptor.Encrypt(job.InputPath, job.OutputPath, job.Key, worker.ReportProgress, job.Token)
                : _encryptor.Decrypt(job.InputPath, job.OutputPath, job.Key, worker.ReportProgress, job.Token);
        }
        catch (OperationCanceledException)
        {
            e.Cancel = true;
        }
        // Інші винятки BackgroundWorker сам передасть у RunWorkerCompleted через e.Error
    }

    // Виконується в UI-потоці
    private void Worker_ProgressChanged(object? sender, ProgressChangedEventArgs e)
    {
        _progressBar.Value = Math.Clamp(e.ProgressPercentage, 0, 100);
        _percentLabel.Text = $"{e.ProgressPercentage} %";
    }

    // Виконується в UI-потоці після завершення DoWork
    private void Worker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
    {
        _elapsedTimer.Stop();
        UpdateElapsed();
        SetRunning(false);
        _cancellation?.Dispose();
        _cancellation = null;

        if (e.Error is not null)
        {
            _statusLabel.Text = "Помилка.";
            _progressBar.Value = 0;
            ShowError(DescribeError(e.Error));
            return;
        }

        if (e.Cancelled)
        {
            _statusLabel.Text = "Операцію скасовано, недописаний файл видалено.";
            _progressBar.Value = 0;
            _percentLabel.Text = "0 %";
            return;
        }

        var result = (EncryptionResult)e.Result!;
        _statusLabel.Text = result.Encrypted ? "Файл зашифровано." : "Файл розшифровано.";
        MessageBox.Show(this,
            $"{(result.Encrypted ? "Шифрування" : "Розшифрування")} завершено успішно.\n\n" +
            $"Назва файлу: {result.OutputFileName}\n" +
            $"Розташування: {Path.GetDirectoryName(result.OutputPath)}\n" +
            $"Розмір: {result.OutputSizeText}\n" +
            $"Затрачений час: {FormatTime(result.Elapsed)}",
            "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static string DescribeError(Exception error) => error switch
    {
        InvalidPasswordException => "Неправильний ключ. Файл не можна розшифрувати цим ключем.",
        InvalidDataException ex => ex.Message,
        CryptographicException ex => $"Помилка криптографії: {ex.Message}",
        FileNotFoundException ex => $"Файл не знайдено: {ex.FileName}",
        UnauthorizedAccessException => "Немає доступу до файлу або папки (перевірте права чи атрибут «лише читання»).",
        IOException ex => $"Помилка вводу-виводу (файл зайнятий іншою програмою або закінчилось місце): {ex.Message}",
        ArgumentException ex => ex.Message,
        _ => $"Неочікувана помилка: {error.Message}"
    };

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_worker.IsBusy)
            return;

        e.Cancel = true; // поки працює фоновий потік, вікно не закриваємо
        if (MessageBox.Show(this, "Операція ще виконується. Скасувати її та закрити програму?", "Підтвердження",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            _cancellation?.Cancel();
            _worker.CancelAsync();
            // Закриваємо вікно, щойно фонова робота завершиться (і недописаний файл буде видалено)
            _worker.RunWorkerCompleted += (_, _) => BeginInvoke(Close);
        }
    }

    // ================= Допоміжне =================

    private void UpdateElapsed() =>
        _elapsedLabel.Text = $"Минуло: {FormatTime(DateTime.Now - _startTime)}";

    private static string FormatTime(TimeSpan time) => $"{(int)time.TotalMinutes:00}:{time.Seconds:00}.{time.Milliseconds / 100}";

    private void SetRunning(bool running)
    {
        _encryptButton.Enabled = !running;
        _decryptButton.Enabled = !running;
        _browseButton.Enabled = !running;
        _fileTextBox.ReadOnly = running;
        _keyTextBox.ReadOnly = running;
        _cancelButton.Enabled = running;
    }

    private void ShowError(string message) =>
        MessageBox.Show(this, message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void BuildLayout()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Шифрування файлів (AES-256)";
        ClientSize = new Size(640, 300);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);

        Controls.Add(new Label { Text = "Файл:", Location = new Point(16, 22), AutoSize = true });
        _fileTextBox.SetBounds(90, 18, 420, 27);
        _fileTextBox.PlaceholderText = "Шлях до файлу довільного розміру та формату";
        Controls.Add(_fileTextBox);
        _browseButton.Text = "Огляд…";
        _browseButton.SetBounds(520, 16, 104, 31);
        Controls.Add(_browseButton);

        Controls.Add(new Label { Text = "Ключ:", Location = new Point(16, 64), AutoSize = true });
        _keyTextBox.SetBounds(90, 60, 300, 27);
        _keyTextBox.UseSystemPasswordChar = true;
        _keyTextBox.PlaceholderText = "Пароль для шифрування";
        Controls.Add(_keyTextBox);
        _showKeyCheckBox.Text = "Показати ключ";
        _showKeyCheckBox.Location = new Point(400, 62);
        _showKeyCheckBox.AutoSize = true;
        Controls.Add(_showKeyCheckBox);

        _encryptButton.Text = "🔒 Зашифрувати";
        _encryptButton.SetBounds(90, 104, 170, 36);
        Controls.Add(_encryptButton);
        _decryptButton.Text = "🔓 Розшифрувати";
        _decryptButton.SetBounds(270, 104, 170, 36);
        Controls.Add(_decryptButton);
        _cancelButton.Text = "Скасувати";
        _cancelButton.SetBounds(450, 104, 120, 36);
        _cancelButton.Enabled = false;
        Controls.Add(_cancelButton);

        _progressBar.SetBounds(16, 160, 540, 28);
        _progressBar.Minimum = 0;
        _progressBar.Maximum = 100;
        Controls.Add(_progressBar);
        _percentLabel.Text = "0 %";
        _percentLabel.SetBounds(564, 160, 60, 28);
        _percentLabel.TextAlign = ContentAlignment.MiddleLeft;
        _percentLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        Controls.Add(_percentLabel);

        _elapsedLabel.Text = "Минуло: 00:00.0";
        _elapsedLabel.SetBounds(16, 200, 300, 24);
        Controls.Add(_elapsedLabel);

        _statusLabel.Text = "Виберіть файл, введіть ключ і натисніть «Зашифрувати» або «Розшифрувати».";
        _statusLabel.SetBounds(16, 232, 608, 50);
        _statusLabel.ForeColor = Color.DimGray;
        Controls.Add(_statusLabel);

        AcceptButton = _encryptButton;
        ResumeLayout(false);
        PerformLayout();
    }
}
