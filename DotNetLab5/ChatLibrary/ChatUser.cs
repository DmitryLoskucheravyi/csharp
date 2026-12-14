using System;

namespace ChatLibrary
{
    /// <summary>Підключений користувач (зберігається лише на сервері).</summary>
    public class ChatUser
    {
        public int Id { get; set; }

        public string Name { get; set; }

        /// <summary>Канал зворотного виклику до клієнта цього користувача.</summary>
        public IChatServiceCallback Callback { get; set; }

        /// <summary>Ідентифікатор WCF-сесії клієнта.</summary>
        public string SessionId { get; set; }

        public DateTime ConnectedAt { get; set; }
    }
}
