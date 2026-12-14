using System;
using System.Runtime.Serialization;

namespace ChatLibrary
{
    /// <summary>Тип повідомлення.</summary>
    [DataContract]
    public enum MessageKind
    {
        [EnumMember] Public,
        [EnumMember] Private,
        [EnumMember] System
    }

    /// <summary>
    /// Повідомлення чату. [DataContract] описує, як об'єкт серіалізується для передачі мережею.
    /// Ім'я відправника та час заповнює сервер — клієнт не може їх підробити.
    /// </summary>
    [DataContract]
    public class ChatMessage
    {
        [DataMember]
        public MessageKind Kind { get; set; }

        /// <summary>Нік відправника (для системних повідомлень — null).</summary>
        [DataMember]
        public string From { get; set; }

        /// <summary>Нік отримувача особистого повідомлення (для групових — null).</summary>
        [DataMember]
        public string To { get; set; }

        [DataMember]
        public string Text { get; set; }

        [DataMember]
        public DateTime Time { get; set; }

        public override string ToString()
        {
            string time = Time.ToString("HH:mm");
            switch (Kind)
            {
                case MessageKind.System:
                    return $"[{time}] * {Text}";
                case MessageKind.Private:
                    return $"[{time}] [ОП {From} → {To}] {Text}";
                default:
                    return $"[{time}] {From}: {Text}";
            }
        }
    }
}
