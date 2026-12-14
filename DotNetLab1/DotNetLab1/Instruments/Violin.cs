namespace DotNetLab1.Instruments;

/// <summary>Скрипка — смичковий струнний інструмент.</summary>
public class Violin : MusicalInstrument
{
    private int _stringsCount;
    private string _size = "4/4";

    // Конструктор за замовчуванням
    public Violin()
        : this("Скрипка", "Yamaha", 12_500m)
    {
    }

    // Конструктор з параметрами №1
    public Violin(string name, string manufacturer, decimal price)
        : this(name, manufacturer, price, 4, "4/4", true)
    {
    }

    // Конструктор з параметрами №2 (повний)
    public Violin(string name, string manufacturer, decimal price, int stringsCount, string size, bool hasBow)
        : base(name, manufacturer, "Ялина та клен", price, 1550)
    {
        StringsCount = stringsCount;
        Size = size;
        HasBow = hasBow;
    }

    // Конструктор копіювання
    public Violin(Violin other)
        : base(other)
    {
        StringsCount = other.StringsCount;
        Size = other.Size;
        HasBow = other.HasBow;
    }

    public int StringsCount
    {
        get => _stringsCount;
        set => _stringsCount = value is < 1 or > 7
            ? throw new ArgumentOutOfRangeException(nameof(StringsCount), value, "Кількість струн скрипки — від 1 до 7.")
            : value;
    }

    /// <summary>Розмір скрипки (4/4, 3/4, 1/2 …).</summary>
    public string Size
    {
        get => _size;
        set => _size = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Розмір не може бути порожнім.", nameof(Size))
            : value.Trim();
    }

    public bool HasBow { get; set; }

    public override void Sound() =>
        Console.WriteLine("  Звук: «Ві-і-і-у-у…» — смичок м'яко ковзає по струнах.");

    public override void Show() =>
        Console.WriteLine($"Інструмент: {Name}");

    public override void Desc() =>
        Console.WriteLine("  Опис: найвищий за звучанням смичковий інструмент з чотирма струнами (соль, ре, ля, мі), " +
                          "основа симфонічного оркестру.");

    public override void History() =>
        Console.WriteLine("  Історія: скрипка з'явилась у Північній Італії на початку XVI ст. Одні з найдавніших " +
                          "збережених скрипок виготовив Андреа Аматі (Кремона); вершиною майстерності вважаються " +
                          "інструменти Антоніо Страдіварі та Гварнері дель Джезу (XVII–XVIII ст.).");

    public override void ShowInfo()
    {
        base.ShowInfo();
        Console.WriteLine($"  Кількість струн:   {StringsCount}");
        Console.WriteLine($"  Розмір:            {Size}");
        Console.WriteLine($"  Смичок у комплекті: {(HasBow ? "так" : "ні")}");
    }
}
