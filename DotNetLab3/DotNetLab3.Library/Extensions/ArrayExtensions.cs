namespace DotNetLab3.Extensions;

/// <summary>Узагальнені методи розширення для одновимірних масивів.</summary>
public static class ArrayExtensions
{
    /// <summary>
    /// Визначає, скільки разів значення <paramref name="value"/> зустрічається в масиві.
    /// Обмеження <c>where T : IEquatable&lt;T&gt;</c> гарантує, що елементи вміють порівнюватись
    /// через Equals(T) — без упаковки для значущих типів.
    /// Масив посилального типу може містити null, тому параметри мають тип T?.
    /// </summary>
    public static int CountOf<T>(this T?[] array, T? value) where T : IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(array);

        int count = 0;
        foreach (T? item in array)
        {
            if (AreEqual(item, value))
                count++;
        }
        return count;
    }

    /// <summary>
    /// Варіант для перелічень: System.Enum не реалізує IEquatable&lt;TEnum&gt;,
    /// тому для enum потрібне окреме обмеження <c>where TEnum : struct, Enum</c>.
    /// </summary>
    public static int CountOfEnum<TEnum>(this TEnum[] array, TEnum value) where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(array);

        int count = 0;
        foreach (TEnum item in array)
        {
            if (EqualityComparer<TEnum>.Default.Equals(item, value))
                count++;
        }
        return count;
    }

    /// <summary>
    /// Повертає новий масив того ж типу, що містить лише унікальні елементи
    /// (повтори видаляються, порядок першої появи зберігається).
    /// </summary>
    public static T?[] Unique<T>(this T?[] array) where T : IEquatable<T>
    {
        ArgumentNullException.ThrowIfNull(array);

        var result = new List<T?>(array.Length);
        foreach (T? item in array)
        {
            if (!ContainsItem(item))
                result.Add(item);
        }
        return result.ToArray();

        // Локальна функція: перевіряє, чи вже додано такий елемент
        bool ContainsItem(T? candidate)
        {
            foreach (T? existing in result)
            {
                if (AreEqual(existing, candidate))
                    return true;
            }
            return false;
        }
    }

    /// <summary>Порівнює два значення з урахуванням null для посилальних типів.</summary>
    private static bool AreEqual<T>(T? left, T? right) where T : IEquatable<T>
    {
        if (left is null)
            return right is null;
        return left.Equals(right);
    }
}
