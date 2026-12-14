namespace DotNetLab3.Collections;

/// <summary>Елемент «розширеного словника»: ключ і два значення.</summary>
/// <typeparam name="T">Тип ключа.</typeparam>
/// <typeparam name="U">Тип першого значення.</typeparam>
/// <typeparam name="V">Тип другого значення.</typeparam>
public class ExtendedDictionaryElement<T, U, V> where T : notnull
{
    public ExtendedDictionaryElement(T key, U value1, V value2)
    {
        Key = key;
        Value1 = value1;
        Value2 = value2;
    }

    /// <summary>Ключ (лише для читання — зміна ключа порушила б унікальність у словнику).</summary>
    public T Key { get; }

    /// <summary>Перше значення.</summary>
    public U Value1 { get; set; }

    /// <summary>Друге значення.</summary>
    public V Value2 { get; set; }

    public override string ToString() => $"[{Key}] → ({Value1}; {Value2})";
}
