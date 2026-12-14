namespace DotNetLab1.Instruments;

/// <summary>Різновид тромбона за діапазоном.</summary>
public enum TromboneType
{
    Alto,
    Tenor,
    Bass
}

/// <summary>Тромбон — мідний духовий інструмент з кулісою.</summary>
public class Trombone : MusicalInstrument
{
    private double _tubeLengthCm;

    // Конструктор за замовчуванням
    public Trombone()
        : this("Тромбон", "Bach", 45_000m)
    {
    }

    // Конструктор з параметрами №1
    public Trombone(string name, string manufacturer, decimal price)
        : this(name, manufacturer, price, 270, TromboneType.Tenor, false)
    {
    }

    // Конструктор з параметрами №2 (повний)
    public Trombone(string name, string manufacturer, decimal price, double tubeLengthCm, TromboneType type, bool hasFAttachment)
        : base(name, manufacturer, "Латунь", price, 1450)
    {
        TubeLengthCm = tubeLengthCm;
        Type = type;
        HasFAttachment = hasFAttachment;
    }

    // Конструктор копіювання
    public Trombone(Trombone other)
        : base(other)
    {
        TubeLengthCm = other.TubeLengthCm;
        Type = other.Type;
        HasFAttachment = other.HasFAttachment;
    }

    /// <summary>Довжина труби в сантиметрах.</summary>
    public double TubeLengthCm
    {
        get => _tubeLengthCm;
        set => _tubeLengthCm = value is <= 0 or > 1000
            ? throw new ArgumentOutOfRangeException(nameof(TubeLengthCm), value, "Довжина труби має бути в межах (0; 1000] см.")
            : value;
    }

    public TromboneType Type { get; set; }

    /// <summary>Наявність квартвентиля (F-attachment).</summary>
    public bool HasFAttachment { get; set; }

    public override void Sound() =>
        Console.WriteLine("  Звук: «Ву-а-а-а-у!» — глісандо кулісою вниз.");

    public override void Show() =>
        Console.WriteLine($"Інструмент: {Name}");

    public override void Desc() =>
        Console.WriteLine("  Опис: мідний духовий інструмент, висота звуку змінюється висувною кулісою, " +
                          "а не клапанами; звучить потужно й урочисто.");

    public override void History() =>
        Console.WriteLine("  Історія: тромбон походить від сакбута — інструмента XV ст., що з'явився в Бургундії. " +
                          "Назва з італійської означає «велика труба». У XVI ст. тромбони виготовляли майстри " +
                          "Нюрнберга, а в оркестр їх ввів, зокрема, Бетховен у П'ятій симфонії (1808).");

    public override void ShowInfo()
    {
        base.ShowInfo();
        Console.WriteLine($"  Довжина труби:     {TubeLengthCm} см");
        Console.WriteLine($"  Тип:               {TypeToText(Type)}");
        Console.WriteLine($"  Квартвентиль:      {(HasFAttachment ? "є" : "немає")}");
    }

    private static string TypeToText(TromboneType type) => type switch
    {
        TromboneType.Alto => "альтовий",
        TromboneType.Tenor => "теноровий",
        TromboneType.Bass => "басовий",
        _ => type.ToString()
    };
}
