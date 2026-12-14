using System.Security.Cryptography;

namespace DotNetLab4.Core.Encryption;

/// <summary>Виникає, коли ключ для розшифрування не відповідає ключу, яким файл було зашифровано.</summary>
public class InvalidPasswordException : CryptographicException
{
    public InvalidPasswordException()
        : base("Неправильний ключ шифрування.")
    {
    }
}
