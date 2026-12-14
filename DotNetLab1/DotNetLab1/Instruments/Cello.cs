namespace DotNetLab1.Instruments;

/// <summary>Віолончель — великий смичковий струнний інструмент.</summary>
public class Cello : MusicalInstrument
{
    private string _size = "4/4";
    private int _endpinLengthCm;

    // Конструктор за замовчуванням
    public Cello()
        : this("Віолончель", "Stentor", 38_000m)
    {
    }

    // Конструктор з параметрами №1
    public Cello(string name, string manufacturer, decimal price)
        : this(name, manufacturer, price, "4/4", 50)
    {
    }

    // Конструктор з параметрами №2 (повний)
    public Cello(string name, string manufacturer, decimal price, string size, int endpinLengthCm)
        : base(name, manufacturer, "Ялина та клен", price, 1530)
    {
        Size = size;
        EndpinLengthCm = endpinLengthCm;
    }

    // Конструктор копіювання
    public Cello(Cello other)
        : base(other)
    {
        Size = other.Size;
        EndpinLengthCm = other.EndpinLengthCm;
    }

    /// <summary>Розмір віолончелі (4/4, 3/4, 1/2 …).</summary>
    public string Size
    {
        get => _size;
        set => _size = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Розмір не може бути порожнім.", nameof(Size))
            : value.Trim();
    }

    /// <summary>Довжина шпиля, на який віолончель спирається об підлогу, см.</summary>
    public int EndpinLengthCm
    {
        get => _endpinLengthCm;
        set => _endpinLengthCm = value is < 0 or > 100
            ? throw new ArgumentOutOfRangeException(nameof(EndpinLengthCm), value, "Довжина шпиля — від 0 до 100 см.")
            : value;
    }

    public override void Sound() =>
        Console.WriteLine("  Звук: «Мм-м-у-у-у…» — глибокий оксамитовий низький тон.");

    public override void Show() =>
        Console.WriteLine($"Інструмент: {Name}");

    public override void Desc() =>
        Console.WriteLine("  Опис: смичковий інструмент басово-тенорового регістру, на якому грають сидячи, " +
                          "спираючи корпус на шпиль; тембр найближчий до людського голосу.");

    public override void History() =>
        Console.WriteLine("  Історія: віолончель з'явилась в Італії в першій половині XVI ст.; серед найдавніших " +
                          "збережених — інструменти Андреа Аматі. Сучасний розмір корпусу закріпив Антоніо " +
                          "Страдіварі на початку XVIII ст., а шість сюїт Й. С. Баха зробили її сольним інструментом.");

    public override void ShowInfo()
    {
        base.ShowInfo();
        Console.WriteLine($"  Розмір:            {Size}");
        Console.WriteLine($"  Довжина шпиля:     {EndpinLengthCm} см");
    }
}
