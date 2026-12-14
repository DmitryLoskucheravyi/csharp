using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace DotNetLab4.Core.Encryption;

/// <summary>
/// Шифрування та розшифрування файлів довільного розміру алгоритмом AES-256 (CBC, PKCS7).
/// Ключ виводиться з пароля користувача через PBKDF2 (SHA-256).
/// Клас не залежить від інтерфейсу: прогрес повідомляється через делегат, скасування — через CancellationToken.
/// </summary>
/// <remarks>
/// Формат зашифрованого файлу:
/// [8 байт «DNL4ENC1»][16 байт сіль][16 байт IV][32 байти контрольне значення пароля][шифротекст].
/// </remarks>
public class FileEncryptor
{
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("DNL4ENC1");
    private const int SaltSize = 16;
    private const int IvSize = 16;
    private const int KeySize = 32;
    private const int CheckSize = 32;
    private const int Iterations = 100_000;
    private const int HeaderSize = 8 + SaltSize + IvSize + CheckSize;

    /// <summary>Розмір блоку читання (1 МБ) — файл ніколи не завантажується в пам'ять повністю.</summary>
    public int BufferSize { get; init; } = 1024 * 1024;

    /// <summary>Шифрує файл <paramref name="inputPath"/> у <paramref name="outputPath"/>.</summary>
    /// <param name="progress">Викликається зі значенням 0–100 при зміні відсотка.</param>
    public EncryptionResult Encrypt(string inputPath, string outputPath, string password,
        Action<int>? progress = null, CancellationToken cancellationToken = default)
    {
        ValidateArguments(inputPath, outputPath, password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] iv = RandomNumberGenerator.GetBytes(IvSize);
        (byte[] key, byte[] check) = DeriveKey(password, salt);

        return Process(inputPath, outputPath, encrypt: true, progress, cancellationToken, (input, output) =>
        {
            output.Write(Magic);
            output.Write(salt);
            output.Write(iv);
            output.Write(check);

            // Перетворювач (ICryptoTransform) живе окремо від об'єкта Aes, тому Aes можна звільнити одразу
            using Aes aes = CreateAes(key, iv);
            return new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write, leaveOpen: true);
        });
    }

    /// <summary>Розшифровує файл, зашифрований методом <see cref="Encrypt"/>.</summary>
    /// <exception cref="InvalidPasswordException">Неправильний ключ.</exception>
    /// <exception cref="InvalidDataException">Файл не зашифровано цією програмою або його пошкоджено.</exception>
    public EncryptionResult Decrypt(string inputPath, string outputPath, string password,
        Action<int>? progress = null, CancellationToken cancellationToken = default)
    {
        ValidateArguments(inputPath, outputPath, password);

        return Process(inputPath, outputPath, encrypt: false, progress, cancellationToken, (input, output) =>
        {
            byte[] header = new byte[HeaderSize];
            if (input.ReadAtLeast(header, HeaderSize, throwOnEndOfStream: false) < HeaderSize ||
                !header.AsSpan(0, Magic.Length).SequenceEqual(Magic))
                throw new InvalidDataException("Файл не є зашифрованим файлом цієї програми або пошкоджений.");

            byte[] salt = header[8..(8 + SaltSize)];
            byte[] iv = header[(8 + SaltSize)..(8 + SaltSize + IvSize)];
            byte[] storedCheck = header[(8 + SaltSize + IvSize)..];

            (byte[] key, byte[] check) = DeriveKey(password, salt);
            if (!CryptographicOperations.FixedTimeEquals(check, storedCheck))
                throw new InvalidPasswordException();

            using Aes aes = CreateAes(key, iv);
            return new CryptoStream(output, aes.CreateDecryptor(), CryptoStreamMode.Write, leaveOpen: true);
        });
    }

    /// <summary>
    /// Спільна логіка: відкриває потоки, читає вхідний файл блоками, пише через CryptoStream,
    /// повідомляє прогрес. У разі помилки чи скасування видаляє недописаний вихідний файл.
    /// </summary>
    private EncryptionResult Process(string inputPath, string outputPath, bool encrypt, Action<int>? progress,
        CancellationToken cancellationToken, Func<FileStream, FileStream, CryptoStream> createCryptoStream)
    {
        var stopwatch = Stopwatch.StartNew();
        bool completed = false;
        try
        {
            using (var input = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize))
            using (var output = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize))
            {
                long total = input.Length;
                using (CryptoStream crypto = createCryptoStream(input, output))
                {
                    byte[] buffer = new byte[BufferSize];
                    int lastPercent = -1;
                    int read;

                    progress?.Invoke(0);
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        crypto.Write(buffer, 0, read);

                        int percent = total == 0 ? 100 : (int)(input.Position * 100 / total);
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            progress?.Invoke(percent);
                        }
                    }

                    crypto.FlushFinalBlock(); // тут при розшифруванні перевіряється padding
                }
            }

            progress?.Invoke(100);
            completed = true;
            stopwatch.Stop();
            return new EncryptionResult(inputPath, outputPath, new FileInfo(outputPath).Length, stopwatch.Elapsed, encrypt);
        }
        catch (CryptographicException ex) when (!encrypt && ex is not InvalidPasswordException)
        {
            throw new InvalidDataException("Файл пошкоджено: не вдалося розшифрувати дані.", ex);
        }
        finally
        {
            if (!completed)
                TryDelete(outputPath);
        }
    }

    private static (byte[] Key, byte[] Check) DeriveKey(string password, byte[] salt)
    {
        byte[] material = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize + CheckSize);
        return (material[..KeySize], material[KeySize..]);
    }

    private static Aes CreateAes(byte[] key, byte[] iv)
    {
        Aes aes = Aes.Create();
        aes.Key = key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        return aes;
    }

    private static void ValidateArguments(string inputPath, string outputPath, string password)
    {
        if (string.IsNullOrWhiteSpace(inputPath))
            throw new ArgumentException("Не вибрано вхідний файл.", nameof(inputPath));
        if (string.IsNullOrWhiteSpace(outputPath))
            throw new ArgumentException("Не вибрано файл для збереження.", nameof(outputPath));
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Ключ шифрування не може бути порожнім.", nameof(password));
        if (!File.Exists(inputPath))
            throw new FileNotFoundException("Вхідний файл не знайдено.", inputPath);
        if (string.Equals(Path.GetFullPath(inputPath), Path.GetFullPath(outputPath), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Вхідний і вихідний файли мають бути різними.", nameof(outputPath));
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
