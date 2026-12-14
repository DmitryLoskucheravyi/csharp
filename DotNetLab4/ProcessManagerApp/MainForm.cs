using System.Diagnostics;
using DotNetLab4.Core.Processes;

namespace ProcessManagerApp;

/// <summary>
/// Менеджер процесів: запуск програм, таблиця процесів, завершення та зміна пріоритету.
/// Список процесів збирається у фоновому потоці (Task.Run), щоб інтерфейс не гальмував.
/// </summary>
public class MainForm : Form
{
    private readonly ProcessManager _manager = new();
    private IReadOnlyList<ProcessInfo> _processes = Array.Empty<ProcessInfo>();
    private bool _isLoading;

    private readonly DataGridView _grid = new();
    private readonly TextBox _searchTextBox = new();
    private readonly CheckBox _autoRefreshCheckBox = new();
    private readonly ComboBox _priorityComboBox = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly System.Windows.Forms.Timer _autoRefreshTimer = new() { Interval = 3000 };

    private static readonly ProcessPriorityClass[] Priorities =
    {
        ProcessPriorityClass.Idle,
        ProcessPriorityClass.BelowNormal,
        ProcessPriorityClass.Normal,
        ProcessPriorityClass.AboveNormal,
        ProcessPriorityClass.High,
        ProcessPriorityClass.RealTime
    };

    public MainForm()
    {
        BuildLayout();
        _autoRefreshTimer.Tick += async (_, _) => await RefreshProcessesAsync();
        Shown += async (_, _) => await RefreshProcessesAsync();
    }

    // ================= Дані =================

    private async Task RefreshProcessesAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;
        _statusLabel.Text = "Оновлення списку процесів…";
        try
        {
            // Збирання інформації про сотні процесів займає час — виконуємо в пулі потоків
            _processes = await Task.Run(_manager.GetProcesses);
            FillGrid();
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"Помилка отримання процесів: {ex.Message}";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private void FillGrid()
    {
        int? selectedPid = SelectedProcessId;
        int firstRow = _grid.FirstDisplayedScrollingRowIndex;
        DataGridViewColumn? sortColumn = _grid.SortedColumn;
        SortOrder sortOrder = _grid.SortOrder;

        string filter = _searchTextBox.Text.Trim();
        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (ProcessInfo p in _processes)
        {
            if (filter.Length > 0 && !p.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                continue;

            _grid.Rows.Add(p.Name, p.Id, Math.Round(p.MemoryMb, 1), p.StartTime,
                ProcessManager.PriorityToText(p.Priority), p.ThreadCount, p.WindowTitle);
        }

        if (sortColumn is not null && sortOrder != SortOrder.None)
            _grid.Sort(sortColumn, sortOrder == SortOrder.Ascending
                ? System.ComponentModel.ListSortDirection.Ascending
                : System.ComponentModel.ListSortDirection.Descending);

        RestoreSelection(selectedPid, firstRow);
        _grid.ResumeLayout();

        double totalMemory = _processes.Sum(p => p.MemoryMb);
        _statusLabel.Text = $"Процесів: {_processes.Count} (показано {_grid.Rows.Count}) • " +
                            $"Пам'ять (Working Set): {totalMemory / 1024:0.00} ГБ • Оновлено о {DateTime.Now:HH:mm:ss}";
    }

    private void RestoreSelection(int? pid, int firstRow)
    {
        _grid.ClearSelection();
        if (pid is not null)
        {
            foreach (DataGridViewRow row in _grid.Rows)
            {
                if (row.Cells[1].Value is int id && id == pid)
                {
                    row.Selected = true;
                    _grid.CurrentCell = row.Cells[0];
                    break;
                }
            }
        }
        if (firstRow >= 0 && firstRow < _grid.Rows.Count)
            _grid.FirstDisplayedScrollingRowIndex = firstRow;
    }

    private int? SelectedProcessId =>
        _grid.SelectedRows.Count > 0 && _grid.SelectedRows[0].Cells[1].Value is int pid ? pid : null;

    private string SelectedProcessName =>
        _grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0].Cells[0].Value?.ToString() ?? "?" : "?";

    // ================= Дії =================

    private async void LaunchProgram(string displayName, string fileName)
    {
        try
        {
            int? pid = _manager.Start(fileName);
            _statusLabel.Text = pid is null
                ? $"Запущено «{displayName}»."
                : $"Запущено «{displayName}» (PID {pid}).";
            await Task.Delay(700); // даємо процесу з'явитися в системі
            await RefreshProcessesAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message + (fileName == "winword" ? "\n\nМожливо, Microsoft Word не встановлено." : ""),
                "Помилка запуску", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void KillButton_Click(object? sender, EventArgs e)
    {
        if (SelectedProcessId is not int pid)
        {
            MessageBox.Show(this, "Виберіть процес у таблиці.", "Завершення процесу", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (MessageBox.Show(this, $"Завершити процес «{SelectedProcessName}» (PID {pid})?\nНезбережені дані буде втрачено.",
                "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            _manager.Kill(pid);
            _statusLabel.Text = $"Процес PID {pid} завершено.";
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        await RefreshProcessesAsync();
    }

    private async void ApplyPriorityButton_Click(object? sender, EventArgs e)
    {
        if (SelectedProcessId is not int pid)
        {
            MessageBox.Show(this, "Виберіть процес у таблиці.", "Зміна пріоритету", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ProcessPriorityClass priority = Priorities[_priorityComboBox.SelectedIndex];
        try
        {
            _manager.SetPriority(pid, priority);
            _statusLabel.Text = $"Пріоритет «{SelectedProcessName}» змінено на «{ProcessManager.PriorityToText(priority)}».";
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message + "\n\nДля системних процесів і пріоритету «Реального часу» потрібні права адміністратора.",
                "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        await RefreshProcessesAsync();
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0)
            return;
        string? text = _grid.SelectedRows[0].Cells[4].Value?.ToString();
        int index = Array.FindIndex(Priorities, p => ProcessManager.PriorityToText(p) == text);
        if (index >= 0)
            _priorityComboBox.SelectedIndex = index;
    }

    // ================= Інтерфейс =================

    private void BuildLayout()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Менеджер процесів";
        ClientSize = new Size(1100, 680);
        MinimumSize = new Size(900, 500);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5F);

        // ---- Запуск програм ----
        var launchPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8, 8, 8, 0) };
        launchPanel.Controls.Add(new Label { Text = "Запустити:", AutoSize = true, Margin = new Padding(0, 8, 6, 0) });
        foreach ((string name, string file) in ProcessManager.KnownPrograms)
        {
            var button = new Button { Text = name, AutoSize = true, Height = 30 };
            button.Click += (_, _) => LaunchProgram(name, file);
            launchPanel.Controls.Add(button);
        }

        // ---- Панель інструментів ----
        var toolPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(8, 4, 8, 0) };
        var refreshButton = new Button { Text = "⟳ Оновити", AutoSize = true, Height = 30 };
        refreshButton.Click += async (_, _) => await RefreshProcessesAsync();
        toolPanel.Controls.Add(refreshButton);
        toolPanel.Controls.Add(new Label { Text = "Пошук:", AutoSize = true, Margin = new Padding(16, 8, 4, 0) });
        _searchTextBox.Width = 220;
        _searchTextBox.PlaceholderText = "ім'я процесу";
        _searchTextBox.TextChanged += (_, _) => FillGrid();
        toolPanel.Controls.Add(_searchTextBox);
        _autoRefreshCheckBox.Text = "Автооновлення (3 с)";
        _autoRefreshCheckBox.AutoSize = true;
        _autoRefreshCheckBox.Margin = new Padding(16, 6, 0, 0);
        _autoRefreshCheckBox.CheckedChanged += (_, _) => _autoRefreshTimer.Enabled = _autoRefreshCheckBox.Checked;
        toolPanel.Controls.Add(_autoRefreshCheckBox);

        // ---- Дії з вибраним процесом ----
        var actionPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(8, 6, 8, 0) };
        var killButton = new Button { Text = "✖ Завершити процес", AutoSize = true, Height = 30, ForeColor = Color.DarkRed };
        killButton.Click += KillButton_Click;
        actionPanel.Controls.Add(killButton);
        actionPanel.Controls.Add(new Label { Text = "Пріоритет:", AutoSize = true, Margin = new Padding(24, 8, 4, 0) });
        _priorityComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _priorityComboBox.Width = 180;
        foreach (ProcessPriorityClass p in Priorities)
            _priorityComboBox.Items.Add(ProcessManager.PriorityToText(p));
        _priorityComboBox.SelectedIndex = 2;
        actionPanel.Controls.Add(_priorityComboBox);
        var applyButton = new Button { Text = "Застосувати", AutoSize = true, Height = 30 };
        applyButton.Click += ApplyPriorityButton_Click;
        actionPanel.Controls.Add(applyButton);

        var statusStrip = new StatusStrip();
        _statusLabel.Spring = true;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusStrip.Items.Add(_statusLabel);

        // ---- Таблиця ----
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.RowHeadersVisible = false;
        _grid.BackgroundColor = SystemColors.Window;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        _grid.SelectionChanged += Grid_SelectionChanged;

        AddColumn("Name", "Ім'я процесу", 200, typeof(string));
        AddColumn("Pid", "PID", 70, typeof(int), DataGridViewContentAlignment.MiddleRight);
        AddColumn("Memory", "Пам'ять, МБ", 110, typeof(double), DataGridViewContentAlignment.MiddleRight, "N1");
        AddColumn("StartTime", "Час запуску", 150, typeof(DateTime), format: "dd.MM.yyyy HH:mm:ss", nullValue: "немає доступу");
        AddColumn("Priority", "Пріоритет", 140, typeof(string));
        AddColumn("Threads", "Потоків", 80, typeof(int), DataGridViewContentAlignment.MiddleRight);
        AddColumn("Title", "Заголовок вікна", 300, typeof(string));
        _grid.Columns["Title"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

        Controls.Add(_grid);
        Controls.Add(toolPanel);
        Controls.Add(launchPanel);
        Controls.Add(actionPanel);
        Controls.Add(statusStrip);
        _grid.BringToFront(); // Fill-елемент займає місце, що залишилось після інших Dock-панелей

        ResumeLayout(false);
        PerformLayout();
    }

    private void AddColumn(string name, string header, int width, Type valueType,
        DataGridViewContentAlignment alignment = DataGridViewContentAlignment.MiddleLeft,
        string? format = null, string? nullValue = null)
    {
        var column = new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = header,
            Width = width,
            ValueType = valueType,
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        column.DefaultCellStyle.Alignment = alignment;
        if (format is not null)
            column.DefaultCellStyle.Format = format;
        if (nullValue is not null)
            column.DefaultCellStyle.NullValue = nullValue;
        _grid.Columns.Add(column);
    }
}
