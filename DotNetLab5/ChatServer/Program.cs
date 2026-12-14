using System;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Text;
using ChatLibrary;

namespace ChatServer
{
    internal static class Program
    {
        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.Title = "WCF Chat — сервер";

            // Створюємо об'єкт сервісу самі, щоб підписатися на його журнал.
            // Для InstanceContextMode.Single ServiceHost приймає готовий екземпляр.
            var service = new ChatService();
            service.Log += Console.WriteLine;

            // Адреси, прив'язки та контракти беруться з App.config (секція system.serviceModel)
            using (var host = new ServiceHost(service))
            {
                try
                {
                    host.Open();
                }
                catch (AddressAlreadyInUseException)
                {
                    Console.WriteLine("Порт уже зайнятий — можливо, сервер уже запущено.");
                    Console.ReadLine();
                    return;
                }
                catch (CommunicationException ex)
                {
                    Console.WriteLine($"Не вдалося запустити сервер: {ex.Message}");
                    Console.ReadLine();
                    return;
                }

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Сервер чату запущено.");
                foreach (ServiceEndpoint endpoint in host.Description.Endpoints)
                    Console.WriteLine($"  {endpoint.Address}  ({endpoint.Binding.Name}, {endpoint.Contract.Name})");
                Console.WriteLine("Натисніть Enter, щоб зупинити сервер.");
                Console.WriteLine(new string('-', 60));

                Console.ReadLine();
                host.Close();
            }
        }
    }
}
