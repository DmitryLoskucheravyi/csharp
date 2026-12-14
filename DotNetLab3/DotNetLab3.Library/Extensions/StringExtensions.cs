using System.Globalization;

namespace DotNetLab3.Extensions;

/// <summary>Методи розширення для класу <see cref="string"/>.</summary>
public static class StringExtensions
{
    /// <summary>
    /// Інвертує рядок ("Привіт" → "тівирП").
    /// Назва Invert, а не Reverse, — щоб не плутати з LINQ-методом Enumerable.Reverse,
    /// який для рядка повертає IEnumerable&lt;char&gt;, а не string.
    /// </summary>
    public static string Invert(this string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        char[] chars = source.ToCharArray();
        Array.Reverse(chars);
        return new string(chars);
    }

    /// <summary>
    /// Інвертує рядок за текстовими елементами (графемами), тому коректно працює
    /// з емодзі та комбінованими символами, які займають кілька char.
    /// </summary>
    public static string InvertTextElements(this string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var elements = new List<string>();
        TextElementEnumerator enumerator = StringInfo.GetTextElementEnumerator(source);
        while (enumerator.MoveNext())
            elements.Add(enumerator.GetTextElement());

        elements.Reverse();
        return string.Concat(elements);
    }

    /// <summary>Підраховує кількість входжень символа <paramref name="symbol"/> у рядок.</summary>
    public static int CountOf(this string source, char symbol)
    {
        ArgumentNullException.ThrowIfNull(source);

        int count = 0;
        foreach (char c in source)
        {
            if (c == symbol)
                count++;
        }
        return count;
    }

    /// <summary>Підраховує кількість входжень символа з можливістю ігнорувати регістр.</summary>
    public static int CountOf(this string source, char symbol, bool ignoreCase)
    {
        if (!ignoreCase)
            return source.CountOf(symbol);

        ArgumentNullException.ThrowIfNull(source);
        char target = char.ToLowerInvariant(symbol);
        int count = 0;
        foreach (char c in source)
        {
            if (char.ToLowerInvariant(c) == target)
                count++;
        }
        return count;
    }
}
