using System.ServiceModel;

namespace ChatLibrary
{
    /// <summary>
    /// Callback-контракт: методи, які реалізує КЛІЄНТ і викликає СЕРВЕР.
    /// Усі операції односторонні (IsOneWay) — сервер не чекає відповіді від клієнта.
    /// </summary>
    [ServiceContract]
    public interface IChatServiceCallback
    {
        /// <summary>Нове повідомлення (групове, особисте або системне).</summary>
        [OperationContract(IsOneWay = true)]
        void ReceiveMessage(ChatMessage message);

        /// <summary>Актуальний список користувачів онлайн.</summary>
        [OperationContract(IsOneWay = true)]
        void UpdateUsers(string[] userNames);
    }
}
