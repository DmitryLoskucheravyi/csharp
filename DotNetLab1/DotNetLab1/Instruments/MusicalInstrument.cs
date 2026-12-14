namespace DotNetLab1.Instruments;

/// <summary>
/// Абстрактний базовий клас «Музичний інструмент».
/// Містить спільні характеристики та абстрактні методи, які реалізують нащадки.
/// </summary>
public abstract class MusicalInstrument
{
    private string _name = string.Empty;
    private string _manufacturer = string.Empty;
    private string _material = string.Empty;
    private decimal _price;
    private int _yearOfInvention;

    /// <summary>Кількість створених об'єктів-інструментів (статичний член класу).</summary>
    public static int CreatedCount { get; private set; }

    // Конструктор за замовчуванням
    protected MusicalInstrument()
        : this("Невідомий інструмент", "Невідомий виробник")
    {
    }

    // Конструктор з параметрами №1
    protected MusicalInstrument(string name, string manufacturer)
        : this(name, manufacturer, "Дерево", 0m, 1500)
    {
    }

    // Конструктор з параметрами №2 (повний)
    protected MusicalInstrument(string name, string manufacturer, string material, decimal price, int yearOfInvention)
    {
        // Присвоєння через властивості — щоб спрацювала валідація
        Name = name;
        Manufacturer = manufacturer;
        Material = material;
        Price = price;
        YearOfInvention = yearOfInvention;
        CreatedCount++;
    }

    // Конструктор копіювання
    protected MusicalInstrument(MusicalInstrument other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Name = other.Name;
        Manufacturer = other.Manufacturer;
        Material = other.Material;
        Price = other.Price;
        YearOfInvention = other.YearOfInvention;
        CreatedCount++;
    }

    public string Name
    {
        get => _name;
        set => _name = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Назва інструмента не може бути порожньою.", nameof(Name))
            : value.Trim();
    }

    public string Manufacturer
    {
        get => _manufacturer;
        set => _manufacturer = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Виробник не може бути порожнім.", nameof(Manufacturer))
            : value.Trim();
    }

    public string Material
    {
        get => _material;
        set => _material = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Матеріал не може бути порожнім.", nameof(Material))
            : value.Trim();
    }

    public decimal Price
    {
        get => _price;
        set => _price = value < 0
            ? throw new ArgumentOutOfRangeException(nameof(Price), value, "Ціна не може бути від'ємною.")
            : value;
    }

    public int YearOfInvention
    {
        get => _yearOfInvention;
        set => _yearOfInvention = value is < 1000 or > 2100
            ? throw new ArgumentOutOfRangeException(nameof(YearOfInvention), value, "Рік має бути в межах 1000–2100.")
            : value;
    }

    /// <summary>Видає звук інструмента (текстом у консоль).</summary>
    public abstract void Sound();

    /// <summary>Відображає назву інструмента.</summary>
    public abstract void Show();

    /// <summary>Відображає опис інструмента.</summary>
    public abstract void Desc();

    /// <summary>Відображає історію створення інструмента.</summary>
    public abstract void History();

    /// <summary>Виводить усю доступну інформацію про інструмент.</summary>
    public virtual void ShowInfo()
    {
        Show();
        Console.WriteLine($"  Виробник:          {Manufacturer}");
        Console.WriteLine($"  Матеріал:          {Material}");
        Console.WriteLine($"  Ціна:              {Price:N2} грн");
        Console.WriteLine($"  Рік появи (прибл.): {YearOfInvention}");
        Desc();
        History();
        Sound();
    }

    public override string ToString() => $"{Name} ({Manufacturer}, {Price:N2} грн)";
}
