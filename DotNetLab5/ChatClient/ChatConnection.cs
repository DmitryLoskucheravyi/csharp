using System;
using System.ServiceModel;
using System.Threading.Tasks;
using ChatLibrary;

namespace ChatClient
{
    /// <summary>
    /// З'єднання з сервером чату. Реалізує callback-контракт (сервер викликає ReceiveMessage/UpdateUsers)
    /// і перетворює виклики сервера на звичайні .NET-події для форми.
    /// </summary>
    /// <remarks>
    /// UseSynchronizationContext = false: колбеки виконуються в потоках WCF, а не в UI-потоці.
    /// Інакше виникає взаємне блокування: UI-потік чекає відповіді Connect, а сервер під час Connect
    /// вже надсилає колбек (список користувачів), який теж чекає UI-потоку.
    /// Тому форма сама переносить оновлення в UI-потік через BeginInvoke.
    /// </remarks>
    [CallbackBehavior(ConcurrencyMode = ConcurrencyMode.Multiple, UseSynchronizationContext = false)]
    public class ChatConnection : IChatServiceCallback, IDisposable
    {
        private const string EndpointName = "ChatServiceEndpoint";

        private DuplexChannelFactory<IChatService> _factory;
        private IChatService _proxy;

        public event Action<ChatMessage> MessageReceived;
        public event Action<string[]> UsersUpdated;
        public event Action<string> ConnectionLost;

        public int UserId { get; private set; }

        public string UserName { get; private set; }

        public bool IsConnected => _proxy != null;

        /// <summary>Підключається до сервера (у фоновому потоці, щоб не блокувати інтерфейс).</summary>
        /// <exception cref="FaultException">Сервер відхилив нікнейм.</exception>
        /// <exception cref="EndpointNotFoundException">Сервер не запущено.</exception>
        public async Task ConnectAsync(string userName)
        {
            // Канал створюється за налаштуваннями з App.config (адреса, прив'язка, контракт)
            var factory = new DuplexChannelFactory<IChatService>(new InstanceContext(this), EndpointName);
            IChatService proxy = factory.CreateChannel();
            var channel = (ICommunicationObject)proxy;
            channel.Faulted += (s, e) => OnConnectionLost("З'єднання з сервером розірвано.");

            try
            {
                UserId = await Task.Run(() => proxy.Connect(userName));
            }
            catch
            {
                channel.Abort();
                factory.Abort();
                throw;
            }

            _factory = factory;
            _proxy = proxy;
            UserName = userName.Trim();
        }

        public void SendMessage(string text) => Call(p => p.SendMessage(UserId, text));

        public void SendPrivateMessage(string recipient, string text) => Call(p => p.SendPrivateMessage(UserId, recipient, text));

        /// <summary>Повідомляє серверу про вихід і закриває канал.</summary>
        public void Disconnect()
        {
            IChatService proxy = _proxy;
            if (proxy == null)
                return;

            _proxy = null;
            var channel = (ICommunicationObject)proxy;
            try
            {
                proxy.Disconnect(UserId);
                channel.Close(TimeSpan.FromSeconds(3));
                _factory.Close(TimeSpan.FromSeconds(3));
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException)
            {
                channel.Abort();
                _factory.Abort();
            }
            _factory = null;
        }

        public void Dispose() => Disconnect();

        // ================= Callback-методи (викликає сервер) =================

        public void ReceiveMessage(ChatMessage message) => MessageReceived?.Invoke(message);

        public void UpdateUsers(string[] userNames) => UsersUpdated?.Invoke(userNames ?? new string[0]);

        // ================= Допоміжне =================

        private void Call(Action<IChatService> action)
        {
            IChatService proxy = _proxy;
            if (proxy == null)
                throw new InvalidOperationException("Немає підключення до сервера.");
            try
            {
                action(proxy);
            }
            catch (Exception ex) when (ex is CommunicationException || ex is TimeoutException)
            {
                OnConnectionLost($"Не вдалося надіслати повідомлення: {ex.Message}");
            }
        }

        private void OnConnectionLost(string reason)
        {
            IChatService proxy = _proxy;
            if (proxy == null)
                return;

            _proxy = null;
            ((ICommunicationObject)proxy).Abort();
            _factory?.Abort();
            _factory = null;
            ConnectionLost?.Invoke(reason);
        }
    }
}
