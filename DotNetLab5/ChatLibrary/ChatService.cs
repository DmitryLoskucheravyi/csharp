using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;

namespace ChatLibrary
{
    /// <summary>
    /// Реалізація сервісу чату.
    /// InstanceContextMode.Single — один об'єкт сервісу на всіх клієнтів (спільний список користувачів).
    /// ConcurrencyMode.Multiple — виклики різних клієнтів обробляються паралельно, тому доступ
    /// до списку користувачів синхронізовано через lock.
    /// </summary>
    [ServiceBehavior(InstanceContextMode = InstanceContextMode.Single, ConcurrencyMode = ConcurrencyMode.Multiple)]
    public class ChatService : IChatService
    {
        public const int MaxNameLength = 20;
        public const int MaxMessageLength = 1000;

        private readonly List<ChatUser> _users = new List<ChatUser>();
        private readonly object _sync = new object();
        private int _nextUserId = 1;

        /// <summary>Журнал подій сервера (підписується консольний хост).</summary>
        public event Action<string> Log;

        public int Connect(string userName)
        {
            string name = (userName ?? string.Empty).Trim();
            if (name.Length == 0)
                throw new FaultException("Нікнейм не може бути порожнім.");
            if (name.Length > MaxNameLength)
                throw new FaultException($"Нікнейм задовгий (максимум {MaxNameLength} символів).");

            IChatServiceCallback callback = OperationContext.Current.GetCallbackChannel<IChatServiceCallback>();
            ChatUser user;
            lock (_sync)
            {
                if (_users.Any(u => string.Equals(u.Name, name, StringComparison.OrdinalIgnoreCase)))
                    throw new FaultException($"Нікнейм «{name}» уже зайнятий. Оберіть інший.");

                user = new ChatUser
                {
                    Id = _nextUserId++,
                    Name = name,
                    Callback = callback,
                    SessionId = OperationContext.Current.SessionId,
                    ConnectedAt = DateTime.Now
                };
                _users.Add(user);
            }

            // Якщо клієнт зник без Disconnect (закрили процес, обрив мережі) — прибираємо його
            ICommunicationObject channel = OperationContext.Current.Channel;
            channel.Faulted += (s, e) => RemoveUser(user, "з'єднання розірвано");
            channel.Closed += (s, e) => RemoveUser(user, "з'єднання закрито");

            WriteLog($"Підключився {name} (id={user.Id}). Онлайн: {UsersCount}");
            Broadcast(SystemMessage($"{name} приєднався до чату"));
            BroadcastUsers();
            return user.Id;
        }

        public void Disconnect(int userId)
        {
            ChatUser user = FindCaller(userId);
            if (user != null)
                RemoveUser(user, "вийшов");
        }

        public void SendMessage(int userId, string text)
        {
            ChatUser sender = FindCaller(userId);
            string body = Normalize(text);
            if (sender == null || body == null)
                return;

            Broadcast(new ChatMessage
            {
                Kind = MessageKind.Public,
                From = sender.Name,
                Text = body,
                Time = DateTime.Now
            });
            WriteLog($"Групове повідомлення від {sender.Name}");
        }

        public void SendPrivateMessage(int userId, string recipientName, string text)
        {
            ChatUser sender = FindCaller(userId);
            string body = Normalize(text);
            if (sender == null || body == null)
                return;

            ChatUser recipient;
            lock (_sync)
                recipient = _users.FirstOrDefault(u => string.Equals(u.Name, recipientName, StringComparison.OrdinalIgnoreCase));

            if (recipient == null)
            {
                Send(sender, SystemMessage($"Користувач «{recipientName}» не в мережі, повідомлення не доставлено."));
                return;
            }

            var message = new ChatMessage
            {
                Kind = MessageKind.Private,
                From = sender.Name,
                To = recipient.Name,
                Text = body,
                Time = DateTime.Now
            };

            // Особисте повідомлення бачать лише отримувач і відправник
            Send(recipient, message);
            if (recipient != sender)
                Send(sender, message);

            // Текст особистих повідомлень у журнал не пишемо
            WriteLog($"Особисте повідомлення {sender.Name} → {recipient.Name}");
        }

        // ================= Допоміжні методи =================

        private int UsersCount
        {
            get { lock (_sync) return _users.Count; }
        }

        /// <summary>
        /// Повертає користувача, лише якщо id належить тому самому клієнту, що робить виклик
        /// (порівнюємо ідентифікатори сесій) — так не можна писати від чужого імені.
        /// </summary>
        private ChatUser FindCaller(int userId)
        {
            string sessionId = OperationContext.Current?.SessionId;
            lock (_sync)
                return _users.FirstOrDefault(u => u.Id == userId && u.SessionId == sessionId);
        }

        private void RemoveUser(ChatUser user, string reason)
        {
            lock (_sync)
            {
                if (!_users.Remove(user))
                    return; // уже видалено (наприклад, Disconnect, а потім Closed)
            }

            WriteLog($"Відключився {user.Name} ({reason}). Онлайн: {UsersCount}");
            Broadcast(SystemMessage($"{user.Name} вийшов з чату"));
            BroadcastUsers();
        }

        private void Broadcast(ChatMessage message)
        {
            foreach (ChatUser user in Snapshot())
                Send(user, message);
        }

        private void BroadcastUsers()
        {
            List<ChatUser> users = Snapshot();
            string[] names = users.Select(u => u.Name).OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase).ToArray();
            foreach (ChatUser user in users)
                Invoke(user, cb => cb.UpdateUsers(names));
        }

        private void Send(ChatUser user, ChatMessage message) => Invoke(user, cb => cb.ReceiveMessage(message));

        /// <summary>Викликає метод клієнта; якщо клієнт недоступний — видаляє його зі списку.</summary>
        private void Invoke(ChatUser user, Action<IChatServiceCallback> action)
        {
            try
            {
                action(user.Callback);
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException || ex is ObjectDisposedException)
            {
                RemoveUser(user, "клієнт недоступний");
            }
        }

        /// <summary>Копія списку — щоб не тримати lock під час мережевих викликів і не змінювати колекцію в foreach.</summary>
        private List<ChatUser> Snapshot()
        {
            lock (_sync)
                return _users.ToList();
        }

        private static ChatMessage SystemMessage(string text) =>
            new ChatMessage { Kind = MessageKind.System, Text = text, Time = DateTime.Now };

        private static string Normalize(string text)
        {
            string body = (text ?? string.Empty).Trim();
            if (body.Length == 0)
                return null;
            return body.Length > MaxMessageLength ? body.Substring(0, MaxMessageLength) : body;
        }

        private void WriteLog(string text) => Log?.Invoke($"[{DateTime.Now:HH:mm:ss}] {text}");
    }
}
