using System.Globalization;
using System.Text;
using DotNetLab1.Instruments;

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA"); // формат чисел: 12 500,00

// Об'єкти, створені різними конструкторами
var violin = new Violin();                                                     // за замовчуванням
var trombone = new Trombone("Бас-тромбон", "Yamaha", 98_000m, 290, TromboneType.Bass, true); // повний
var ukulele = new Ukulele("Укулеле концертне", "Fender", 4_200m);              // з параметрами №1
var cello = new Cello("Віолончель", "Strunal", 52_000m, "3/4", 45);            // повний
var violinCopy = new Violin(violin);                                           // копіювання

// Масив посилань на абстрактний клас, якому присвоюються об'єкти нащадків
// (створити об'єкт абстрактного класу не можна: new MusicalInstrument() → помилка CS0144)
MusicalInstrument[] instruments = { violin, trombone, ukulele, cello, violinCopy };

Console.WriteLine("=== Завдання 1. Виклик абстрактних методів через посилання на базовий клас ===");
foreach (MusicalInstrument instrument in instruments)
{
    Console.WriteLine(new string('-', 70));
    instrument.Show();     // поліморфізм: викликається override конкретного класу
    instrument.Sound();
}

Console.WriteLine();
Console.WriteLine("=== Опис та історія кожного інструмента ===");
foreach (MusicalInstrument instrument in instruments)
{
    Console.WriteLine(new string('-', 70));
    instrument.Show();
    instrument.Desc();
    instrument.History();
}

Console.WriteLine();
Console.WriteLine("=== ShowInfo(): уся доступна інформація ===");
foreach (MusicalInstrument instrument in instruments)
{
    Console.WriteLine(new string('=', 70));
    instrument.ShowInfo();
}

Console.WriteLine();
Console.WriteLine("=== Конструктор копіювання: копія — незалежний об'єкт ===");
violinCopy.Name = "Скрипка (копія)";
violinCopy.Price = 9_900m;
violinCopy.HasBow = false;
Console.WriteLine($"Оригінал: {violin}, смичок: {(violin.HasBow ? "так" : "ні")}");
Console.WriteLine($"Копія:    {violinCopy}, смичок: {(violinCopy.HasBow ? "так" : "ні")}");

Console.WriteLine();
Console.WriteLine("=== Методи встановлення та читання значень (властивості) ===");
ukulele.Type = UkuleleType.Tenor;
ukulele.Price = 5_100m;
Console.WriteLine($"Після зміни: {ukulele.Name}, тип = {ukulele.Type} (значення enum), ціна = {ukulele.Price:N2} грн");
Console.WriteLine($"Читання: виробник віолончелі — {cello.Manufacturer}, розмір — {cello.Size}");

Console.WriteLine();
Console.WriteLine("=== Перевірка коректності значень (винятки) ===");
TrySet("Від'ємна ціна тромбона", () => trombone.Price = -100m);
TrySet("8 струн у скрипки", () => violin.StringsCount = 8);
TrySet("5 струн в укулеле", () => ukulele.StringsCount = 5);
TrySet("Порожня назва віолончелі", () => cello.Name = "  ");

Console.WriteLine();
Console.WriteLine("=== Статичний член класу ===");
Console.WriteLine($"Усього створено інструментів: {MusicalInstrument.CreatedCount}");

Console.WriteLine();
if (!Console.IsInputRedirected)
{
    Console.WriteLine("Натисніть будь-яку клавішу для завершення...");
    Console.ReadKey();
}

// Локальна функція для демонстрації перехоплення винятків
static void TrySet(string description, Action action)
{
    try
    {
        action();
        Console.WriteLine($"{description}: значення встановлено");
    }
    catch (ArgumentOutOfRangeException ex)
    {
        Console.WriteLine($"{description}: помилка — {CleanMessage(ex)} (передано: {ex.ActualValue})");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"{description}: помилка — {CleanMessage(ex)}");
    }
}

// Повідомлення винятку без службового хвоста «(Parameter '...')»
static string CleanMessage(ArgumentException ex)
{
    string message = ex.Message;
    int index = message.IndexOf(" (Parameter", StringComparison.Ordinal);
    return index > 0 ? message[..index] : message;
}
