namespace DotNetLab1.Instruments;

/// <summary>Різновид укулеле за розміром.</summary>
public enum UkuleleType
{
    Soprano,
    Concert,
    Tenor,
    Baritone
}

/// <summary>Укулеле — невеликий щипковий струнний інструмент.</summary>
public class Ukulele : MusicalInstrument
{
    private int _stringsCount;

    // Конструктор за замовчуванням
    public Ukulele()
        : this("Укулеле", "Kala", 2_800m)
    {
    }

    // Конструктор з параметрами №1
    public Ukulele(string name, string manufacturer, decimal price)
        : this(name, manufacturer, price, UkuleleType.Soprano, 4)
    {
    }

    // Конструктор з параметрами №2 (повний)
    public Ukulele(string name, string manufacturer, decimal price, UkuleleType type, int stringsCount)
        : base(name, manufacturer, "Червоне дерево", price, 1879)
    {
        Type = type;
        StringsCount = stringsCount;
    }

    // Конструктор копіювання
    public Ukulele(Ukulele other)
        : base(other)
    {
        Type = other.Type;
        StringsCount = other.StringsCount;
    }

    public UkuleleType Type { get; set; }

    public int StringsCount
    {
        get => _stringsCount;
        set => _stringsCount = value is not (4 or 6 or 8)
            ? throw new ArgumentOutOfRangeException(nameof(StringsCount), value, "Укулеле має 4, 6 або 8 струн.")
            : value;
    }

    public override void Sound() =>
        Console.WriteLine("  Звук: «Брінь-брінь-трінь!» — легкий дзвінкий акорд.");

    public override void Show() =>
        Console.WriteLine($"Інструмент: {Name}");

    public override void Desc() =>
        Console.WriteLine("  Опис: маленька чотириструнна «гітара» з яскравим, світлим звучанням; " +
                          "символ гавайської музики.");

    public override void History() =>
        Console.WriteLine("  Історія: у 1879 р. португальські іммігранти з острова Мадейра привезли на Гаваї " +
                          "інструмент машете (брагінья). Майстри Мануель Нунеш, Аугушту Діаш і Жозе ду Еспіріту " +
                          "Санту створили на його основі укулеле; назва означає «стрибуча блоха».");

    public override void ShowInfo()
    {
        base.ShowInfo();
        Console.WriteLine($"  Тип:               {TypeToText(Type)}");
        Console.WriteLine($"  Кількість струн:   {StringsCount}");
    }

    private static string TypeToText(UkuleleType type) => type switch
    {
        UkuleleType.Soprano => "сопрано",
        UkuleleType.Concert => "концертне",
        UkuleleType.Tenor => "тенор",
        UkuleleType.Baritone => "баритон",
        _ => type.ToString()
    };
}
