using System.ServiceModel;

namespace ChatLibrary
{
    /// <summary>
    /// Контракт сервісу чату. CallbackContract — дуплексний зв'язок: сервер може сам викликати
    /// методи клієнта (надсилати йому повідомлення та список користувачів).
    /// </summary>
    [ServiceContract(CallbackContract = typeof(IChatServiceCallback), SessionMode = SessionMode.Required)]
    public interface IChatService
    {
        /// <summary>Підключає користувача з нікнеймом і повертає його ідентифікатор.</summary>
        /// <exception cref="FaultException">Нікнейм порожній, задовгий або вже зайнятий.</exception>
        [OperationContract]
        int Connect(string userName);

        /// <summary>Відключає користувача.</summary>
        [OperationContract(IsOneWay = true)]
        void Disconnect(int userId);

        /// <summary>Надсилає повідомлення в груповий чат (усім користувачам).</summary>
        [OperationContract(IsOneWay = true)]
        void SendMessage(int userId, string text);

        /// <summary>Надсилає особисте повідомлення користувачу з заданим ніком.</summary>
        [OperationContract(IsOneWay = true)]
        void SendPrivateMessage(int userId, string recipientName, string text);
    }
}
