using System;
using System.Drawing;
using System.ServiceModel;
using System.Windows.Forms;
using ChatLibrary;

namespace ChatClient
{
    /// <summary>Вікно клієнта чату.</summary>
    public class MainForm : Form
    {
        private const string EveryoneItem = "» Усі (груповий чат)";

        private readonly ChatConnection _connection = new ChatConnection();

        private readonly TextBox _nameTextBox = new TextBox();
        private readonly Button _connectButton = new Button();
        private readonly Button _disconnectButton = new Button();
        private readonly Label _statusLabel = new Label();
        private readonly RichTextBox _chatBox = new RichTextBox();
        private readonly Label _usersLabel = new Label();
        private readonly ListBox _usersListBox = new ListBox();
        private readonly Label _recipientLabel = new Label();
        private readonly TextBox _messageTextBox = new TextBox();
        private readonly Button _sendButton = new Button();

        private string[] _userNames = new string[0];

        public MainForm()
        {
            BuildLayout();

            // Події з'єднання надходять із потоків WCF — переносимо їх у UI-потік
            _connection.MessageReceived += message => RunOnUi(() => AppendMessage(message));
            _connection.UsersUpdated += users => RunOnUi(() => ShowUsers(users));
            _connection.ConnectionLost += reason => RunOnUi(() => OnDisconnected(reason));

            _connectButton.Click += ConnectButton_Click;
            _disconnectButton.Click += (s, e) => DisconnectFromServer();
            _sendButton.Click += (s, e) => SendCurrentMessage();
            _usersListBox.SelectedIndexChanged += (s, e) => UpdateRecipientLabel();
            _usersListBox.DoubleClick += (s, e) => _messageTextBox.Focus();
            _nameTextBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter && _connectButton.Enabled)
                {
                    e.SuppressKeyPress = true;
                    ConnectButton_Click(s, e);
                }
            };
            _messageTextBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SendCurrentMessage();
                }
            };
            FormClosing += (s, e) => _connection.Disconnect();

            SetConnectedState(false);
        }

        // ================= Підключення / відключення =================

        private async void ConnectButton_Click(object sender, EventArgs e)
        {
            string name = _nameTextBox.Text.Trim();
            if (name.Length == 0)
            {
                ShowWarning("Введіть нікнейм.");
                return;
            }

            _connectButton.Enabled = false;
            _nameTextBox.ReadOnly = true;
            _statusLabel.Text = "Підключення…";
            try
            {
                await _connection.ConnectAsync(name);
                SetConnectedState(true);
                Text = $"WCF Chat — {_connection.UserName}";
                _statusLabel.Text = $"Ви в мережі як «{_connection.UserName}»";
                _messageTextBox.Focus();
            }
            catch (FaultException ex)
            {
                ResetAfterFailedConnect();
                ShowWarning(ex.Message); // нікнейм зайнятий / некоректний
            }
            catch (EndpointNotFoundException)
            {
                ResetAfterFailedConnect();
                ShowWarning("Сервер недоступний. Переконайтеся, що ChatServer запущено.");
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException)
            {
                ResetAfterFailedConnect();
                ShowWarning($"Помилка зв'язку з сервером: {ex.Message}");
            }
        }

        private void ResetAfterFailedConnect()
        {
            SetConnectedState(false);
            _statusLabel.Text = "Не підключено";
        }

        private void DisconnectFromServer()
        {
            _connection.Disconnect();
            OnDisconnected("Ви вийшли з чату.");
        }

        private void OnDisconnected(string reason)
        {
            SetConnectedState(false);
            ShowUsers(new string[0]);
            Text = "WCF Chat — клієнт";
            _statusLabel.Text = "Не підключено";
            AppendSystemLine(reason);
        }

        private void SetConnectedState(bool connected)
        {
            _nameTextBox.ReadOnly = connected;
            _connectButton.Enabled = !connected;
            _disconnectButton.Enabled = connected;
            _messageTextBox.Enabled = connected;
            _sendButton.Enabled = connected;
            _usersListBox.Enabled = connected;
        }

        // ================= Повідомлення =================

        private void SendCurrentMessage()
        {
            string text = _messageTextBox.Text.Trim();
            if (!_connection.IsConnected || text.Length == 0)
                return;

            string recipient = SelectedRecipient;
            if (recipient == null)
                _connection.SendMessage(text);
            else
                _connection.SendPrivateMessage(recipient, text);

            _messageTextBox.Clear();
        }

        /// <summary>Нік вибраного отримувача або null для групового чату.</summary>
        private string SelectedRecipient
        {
            get
            {
                int index = _usersListBox.SelectedIndex - 1; // 0-й елемент — «Усі»
                return index >= 0 && index < _userNames.Length ? _userNames[index] : null;
            }
        }

        private void AppendMessage(ChatMessage message)
        {
            string time = $"[{message.Time:HH:mm}] ";
            switch (message.Kind)
            {
                case MessageKind.System:
                    AppendSystemLine(message.Text, message.Time);
                    break;

                case MessageKind.Private:
                    bool outgoing = string.Equals(message.From, _connection.UserName, StringComparison.OrdinalIgnoreCase);
                    string header = outgoing ? $"[ОП для {message.To}] " : $"[ОП від {message.From}] ";
                    AppendText(time, Color.Gray, FontStyle.Regular);
                    AppendText(header, Color.DarkMagenta, FontStyle.Bold);
                    AppendText(message.Text + Environment.NewLine, Color.DarkMagenta, FontStyle.Italic);
                    break;

                default:
                    bool mine = string.Equals(message.From, _connection.UserName, StringComparison.OrdinalIgnoreCase);
                    AppendText(time, Color.Gray, FontStyle.Regular);
                    AppendText(message.From + ": ", mine ? Color.RoyalBlue : Color.SeaGreen, FontStyle.Bold);
                    AppendText(message.Text + Environment.NewLine, Color.Black, FontStyle.Regular);
                    break;
            }
        }

        private void AppendSystemLine(string text, DateTime? time = null)
        {
            AppendText($"[{(time ?? DateTime.Now):HH:mm}] * {text}{Environment.NewLine}", Color.DimGray, FontStyle.Italic);
        }

        private void AppendText(string text, Color color, FontStyle style)
        {
            _chatBox.SelectionStart = _chatBox.TextLength;
            _chatBox.SelectionLength = 0;
            _chatBox.SelectionColor = color;
            _chatBox.SelectionFont = new Font(_chatBox.Font, style);
            _chatBox.AppendText(text);
            _chatBox.ScrollToCaret();
        }

        // ================= Список користувачів =================

        private void ShowUsers(string[] users)
        {
            string previous = SelectedRecipient;
            _userNames = users;

            _usersListBox.BeginUpdate();
            _usersListBox.Items.Clear();
            _usersListBox.Items.Add(EveryoneItem);
            foreach (string user in users)
            {
                bool isMe = string.Equals(user, _connection.UserName, StringComparison.OrdinalIgnoreCase);
                _usersListBox.Items.Add(isMe ? $"{user} (ви)" : user);
            }

            int restored = previous == null ? -1 : Array.FindIndex(users, u => u == previous);
            _usersListBox.SelectedIndex = restored >= 0 ? restored + 1 : 0;
            _usersListBox.EndUpdate();

            _usersLabel.Text = $"Онлайн ({users.Length}):";
            UpdateRecipientLabel();
        }

        private void UpdateRecipientLabel()
        {
            string recipient = SelectedRecipient;
            _recipientLabel.Text = recipient == null ? "Кому: усім" : $"Кому: {recipient} (особисто)";
            _recipientLabel.ForeColor = recipient == null ? Color.Black : Color.DarkMagenta;
        }

        // ================= Допоміжне =================

        private void RunOnUi(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
                return;
            BeginInvoke(action);
        }

        private void ShowWarning(string text) =>
            MessageBox.Show(this, text, "WCF Chat", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private void BuildLayout()
        {
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "WCF Chat — клієнт";
            ClientSize = new Size(820, 560);
            MinimumSize = new Size(640, 420);
            StartPosition = FormStartPosition.WindowsDefaultLocation;
            Font = new Font("Segoe UI", 10F);

            // ---- Верхня панель: нікнейм і підключення ----
            // Початкова ширина панелей = ширині вікна, інакше прив'язки Anchor.Right розраховуються від 200 px
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 48, Width = ClientSize.Width };
            topPanel.Controls.Add(new Label { Text = "Нікнейм:", Location = new Point(10, 14), AutoSize = true });
            _nameTextBox.SetBounds(85, 11, 170, 27);
            _nameTextBox.MaxLength = ChatService.MaxNameLength;
            topPanel.Controls.Add(_nameTextBox);
            _connectButton.Text = "Підключитися";
            _connectButton.SetBounds(265, 9, 125, 31);
            topPanel.Controls.Add(_connectButton);
            _disconnectButton.Text = "Відключитися";
            _disconnectButton.SetBounds(398, 9, 125, 31);
            topPanel.Controls.Add(_disconnectButton);
            _statusLabel.SetBounds(535, 14, 280, 24);
            _statusLabel.ForeColor = Color.DimGray;
            _statusLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            topPanel.Controls.Add(_statusLabel);

            // ---- Права панель: користувачі онлайн ----
            var usersPanel = new Panel { Dock = DockStyle.Right, Width = 220, Padding = new Padding(6, 0, 10, 0) };
            _usersListBox.Dock = DockStyle.Fill;
            _usersListBox.IntegralHeight = false;
            usersPanel.Controls.Add(_usersListBox);
            _usersLabel.Text = "Онлайн (0):";
            _usersLabel.Dock = DockStyle.Top;
            _usersLabel.Height = 24;
            usersPanel.Controls.Add(_usersLabel);
            var hint = new Label
            {
                Text = "Виберіть користувача для особистого повідомлення",
                Dock = DockStyle.Bottom,
                Height = 40,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5F)
            };
            usersPanel.Controls.Add(hint);

            // ---- Нижня панель: введення повідомлення ----
            var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 76, Width = ClientSize.Width };
            _recipientLabel.SetBounds(10, 6, 500, 22);
            bottomPanel.Controls.Add(_recipientLabel);
            _messageTextBox.SetBounds(10, 32, 680, 27);
            _messageTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _messageTextBox.MaxLength = ChatService.MaxMessageLength;
            bottomPanel.Controls.Add(_messageTextBox);
            _sendButton.Text = "Надіслати";
            _sendButton.SetBounds(700, 30, 110, 31);
            _sendButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            bottomPanel.Controls.Add(_sendButton);

            // ---- Центр: історія повідомлень ----
            _chatBox.Dock = DockStyle.Fill;
            _chatBox.ReadOnly = true;
            _chatBox.BackColor = Color.White;
            _chatBox.BorderStyle = BorderStyle.FixedSingle;
            _chatBox.Font = new Font("Segoe UI", 10.5F);
            _chatBox.DetectUrls = false;

            Controls.Add(_chatBox);
            Controls.Add(usersPanel);
            Controls.Add(bottomPanel);
            Controls.Add(topPanel);
            _chatBox.BringToFront();

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
