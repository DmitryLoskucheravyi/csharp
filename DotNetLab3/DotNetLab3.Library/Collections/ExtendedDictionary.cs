using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace DotNetLab3.Collections;

/// <summary>
/// «Розширений словник»: кожному ключу відповідають два значення.
/// Підтримує індексацію за ключем і перебір у циклі foreach.
/// </summary>
/// <typeparam name="T">Тип ключа.</typeparam>
/// <typeparam name="U">Тип першого значення.</typeparam>
/// <typeparam name="V">Тип другого значення.</typeparam>
public class ExtendedDictionary<T, U, V> : IEnumerable<ExtendedDictionaryElement<T, U, V>> where T : notnull
{
    private readonly List<ExtendedDictionaryElement<T, U, V>> _items = new();

    // Лічильник змін: енумератор перевіряє, що колекцію не змінили під час foreach
    private int _version;

    /// <summary>Кількість елементів у словнику.</summary>
    public int Count => _items.Count;

    /// <summary>Повертає елемент за ключем; якщо ключа немає — KeyNotFoundException.</summary>
    public ExtendedDictionaryElement<T, U, V> this[T key]
    {
        get
        {
            int index = IndexOfKey(key);
            if (index < 0)
                throw new KeyNotFoundException($"Ключ «{key}» відсутній у словнику.");
            return _items[index];
        }
    }

    /// <summary>Додає елемент із заданим ключем і двома значеннями.</summary>
    /// <exception cref="ArgumentException">Елемент з таким ключем уже існує.</exception>
    public void Add(T key, U value1, V value2) =>
        Add(new ExtendedDictionaryElement<T, U, V>(key, value1, value2));

    /// <summary>Додає готовий елемент.</summary>
    public void Add(ExtendedDictionaryElement<T, U, V> element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (ContainsKey(element.Key))
            throw new ArgumentException($"Елемент з ключем «{element.Key}» уже існує.", nameof(element));

        _items.Add(element);
        _version++;
    }

    /// <summary>Видаляє елемент за ключем. Повертає false, якщо ключа немає.</summary>
    public bool Remove(T key)
    {
        int index = IndexOfKey(key);
        if (index < 0)
            return false;

        _items.RemoveAt(index);
        _version++;
        return true;
    }

    /// <summary>Перевіряє, чи є елемент із заданим ключем.</summary>
    public bool ContainsKey(T key) => IndexOfKey(key) >= 0;

    /// <summary>Перевіряє, чи є елемент, у якого збігаються обидва значення.</summary>
    public bool ContainsValue(U value1, V value2)
    {
        foreach (ExtendedDictionaryElement<T, U, V> item in _items)
        {
            if (EqualityComparer<U>.Default.Equals(item.Value1, value1) &&
                EqualityComparer<V>.Default.Equals(item.Value2, value2))
                return true;
        }
        return false;
    }

    /// <summary>Перевіряє, чи є елемент із заданим першим значенням.</summary>
    public bool ContainsValue1(U value1) =>
        _items.Exists(item => EqualityComparer<U>.Default.Equals(item.Value1, value1));

    /// <summary>Перевіряє, чи є елемент із заданим другим значенням.</summary>
    public bool ContainsValue2(V value2) =>
        _items.Exists(item => EqualityComparer<V>.Default.Equals(item.Value2, value2));

    /// <summary>Безпечне отримання елемента без винятку.</summary>
    public bool TryGetValue(T key, [NotNullWhen(true)] out ExtendedDictionaryElement<T, U, V>? element)
    {
        int index = IndexOfKey(key);
        element = index >= 0 ? _items[index] : null;
        return element is not null;
    }

    /// <summary>Видаляє всі елементи.</summary>
    public void Clear()
    {
        _items.Clear();
        _version++;
    }

    // Реалізація IEnumerable<T>: саме цей метод використовує foreach
    public IEnumerator<ExtendedDictionaryElement<T, U, V>> GetEnumerator() => new Enumerator(this);

    // Явна реалізація неузагальненого IEnumerable
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // Альтернатива власному енумератору — ітератор з yield:
    // public IEnumerator<ExtendedDictionaryElement<T, U, V>> GetEnumerator()
    // {
    //     foreach (var item in _items) yield return item;
    // }

    private int IndexOfKey(T key)
    {
        ArgumentNullException.ThrowIfNull(key);
        for (int i = 0; i < _items.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(_items[i].Key, key))
                return i;
        }
        return -1;
    }

    /// <summary>Енумератор словника: послідовно повертає елементи для foreach.</summary>
    private sealed class Enumerator : IEnumerator<ExtendedDictionaryElement<T, U, V>>
    {
        private readonly ExtendedDictionary<T, U, V> _dictionary;
        private readonly int _version;
        private int _position = -1;

        public Enumerator(ExtendedDictionary<T, U, V> dictionary)
        {
            _dictionary = dictionary;
            _version = dictionary._version;
        }

        public ExtendedDictionaryElement<T, U, V> Current
        {
            get
            {
                if (_position < 0 || _position >= _dictionary._items.Count)
                    throw new InvalidOperationException("Енумератор не встановлено на елемент.");
                return _dictionary._items[_position];
            }
        }

        object IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_version != _dictionary._version)
                throw new InvalidOperationException("Словник змінено під час перебору.");

            _position++;
            return _position < _dictionary._items.Count;
        }

        public void Reset()
        {
            if (_version != _dictionary._version)
                throw new InvalidOperationException("Словник змінено під час перебору.");
            _position = -1;
        }

        public void Dispose()
        {
            // Некерованих ресурсів немає
        }
    }
}
