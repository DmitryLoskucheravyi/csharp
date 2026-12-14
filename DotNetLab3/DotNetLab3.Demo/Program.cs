using System.Globalization;
using System.Text;
using DotNetLab3.Collections;
using DotNetLab3.Extensions;
using static System.Console; // статичний імпорт: WriteLine замість Console.WriteLine

OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");

// ===================== Завдання 2. Методи розширення =====================
WriteLine("=== Завдання 2.1. Методи розширення для string ===");
string[] samples = { "Hello, World!", "Житомирська політехніка", "", "abracadabra", "Емодзі 😀!" };
foreach (string s in samples)
{
    WriteLine($"Рядок: \"{s}\"");
    WriteLine($"  Invert():              \"{s.Invert()}\"");
    WriteLine($"  InvertTextElements():  \"{s.InvertTextElements()}\"");
    WriteLine($"  CountOf('a'):          {s.CountOf('a')}");
    WriteLine($"  CountOf('о'):          {s.CountOf('о')}");
}
WriteLine($"\"Abracadabra\".CountOf('a', ignoreCase: true) = {"Abracadabra".CountOf('a', ignoreCase: true)}");
WriteLine($"\"Abracadabra\".CountOf('a')                   = {"Abracadabra".CountOf('a')}");
WriteLine();

WriteLine("=== Завдання 2.2. Узагальнені методи розширення для масивів ===");
int[] numbers = { 5, 3, 5, 1, 9, 3, 5, 7, 1 };
double[] doubles = { 1.5, 2.0, 1.5, 3.25, 2.0 };
string?[] words = { "C#", "Java", "C#", null, "Go", "C#", null };
char[] letters = "programming".ToCharArray();
bool[] flags = { true, false, true, true };
Student[] students =
{
    new("Іваненко", "ВТ-24-1"),
    new("Петренко", "ВТ-24-2"),
    new("Іваненко", "ВТ-24-1"), // такий самий запис — record порівнюється за значенням
};
DayOfWeek[] days = { DayOfWeek.Monday, DayOfWeek.Friday, DayOfWeek.Monday };

PrintArray("int[]", numbers);
WriteLine($"  CountOf(5) = {numbers.CountOf(5)}, CountOf(4) = {numbers.CountOf(4)}");
PrintArray("  Unique()", numbers.Unique());

PrintArray("double[]", doubles);
WriteLine($"  CountOf(1.5) = {doubles.CountOf(1.5)}");
PrintArray("  Unique()", doubles.Unique());

PrintArray("string[]", words);
WriteLine($"  CountOf(\"C#\") = {words.CountOf("C#")}, CountOf(null) = {words.CountOf(null)}");
PrintArray("  Unique()", words.Unique());

PrintArray("char[]", letters);
WriteLine($"  CountOf('m') = {letters.CountOf('m')}");
PrintArray("  Unique()", letters.Unique());

PrintArray("bool[]", flags);
WriteLine($"  CountOf(true) = {flags.CountOf(true)}");
PrintArray("  Unique()", flags.Unique());

PrintArray("Student[] (record, реалізує IEquatable<Student>)", students);
WriteLine($"  CountOf(Іваненко, ВТ-24-1) = {students.CountOf(new Student("Іваненко", "ВТ-24-1"))}");
PrintArray("  Unique()", students.Unique());

PrintArray("DayOfWeek[] (enum)", days);
WriteLine($"  CountOfEnum(Monday) = {days.CountOfEnum(DayOfWeek.Monday)}");
WriteLine("  (days.CountOf(...) не скомпілюється: enum не реалізує IEquatable<T>)");
WriteLine();

// ===================== Завдання 3. Узагальнені класи =====================
WriteLine("=== Завдання 3. ExtendedDictionary<int, string, double> (ID → ПІБ, середній бал) ===");
var journal = new ExtendedDictionary<int, string, double>();
journal.Add(1, "Лоскучерявий Д. В.", 91.5);
journal.Add(2, "Коваленко О. І.", 87.0);
journal.Add(new ExtendedDictionaryElement<int, string, double>(3, "Шевчук Т. Г.", 74.25));
journal.Add(4, "Бондар І. С.", 95.0);
WriteLine($"Додано 4 елементи, Count = {journal.Count}");

WriteLine("Перебір у foreach:");
foreach (var elem in journal)
    WriteLine($"  {elem}");

WriteLine($"ContainsKey(2) = {journal.ContainsKey(2)}, ContainsKey(10) = {journal.ContainsKey(10)}");
WriteLine($"ContainsValue(\"Коваленко О. І.\", 87.0) = {journal.ContainsValue("Коваленко О. І.", 87.0)}");
WriteLine($"ContainsValue(\"Коваленко О. І.\", 60.0) = {journal.ContainsValue("Коваленко О. І.", 60.0)}");
WriteLine($"Індексатор journal[3] = {journal[3]}");
WriteLine($"journal[3].Value1 = {journal[3].Value1}, journal[3].Value2 = {journal[3].Value2}");

journal[3].Value2 = 80.0;
WriteLine($"Після journal[3].Value2 = 80.0 → {journal[3]}");

WriteLine($"Remove(2) = {journal.Remove(2)}, Remove(2) ще раз = {journal.Remove(2)}, Count = {journal.Count}");

// Nullable-тип: TryGetValue повертає елемент або null
int? searchedKey = 4;
if (journal.TryGetValue(searchedKey.Value, out var found))
    WriteLine($"TryGetValue({searchedKey}) → {found}");
WriteLine($"TryGetValue(99) → {(journal.TryGetValue(99, out var missing) ? missing.ToString() : "null (елемент відсутній)")}");

WriteLine("Помилкові ситуації:");
Try("Додавання дубліката ключа 1", () => journal.Add(1, "Дублікат", 0));
Try("Звернення journal[42]", () => WriteLine(journal[42]));
Try("Зміна словника під час foreach", () =>
{
    foreach (var elem in journal)
        journal.Add(100 + elem.Key, "Новий", 0);
});
WriteLine();

WriteLine("=== Завдання 3. ExtendedDictionary<string, DateTime, bool> (подія → дата, обов'язкова) ===");
var events = new ExtendedDictionary<string, DateTime, bool>
{
    { "ЛР1", new DateTime(2026, 9, 15), true },
    { "ЛР2", new DateTime(2026, 10, 6), true },
    { "Консультація", new DateTime(2026, 10, 20), false }
};
foreach (var elem in events)
    WriteLine($"  {elem.Key,-14} {elem.Value1:dd.MM.yyyy}  {(elem.Value2 ? "обов'язкова" : "за бажанням")}");
WriteLine($"ContainsValue(06.10.2026, true) = {events.ContainsValue(new DateTime(2026, 10, 6), true)}");
WriteLine($"ContainsValue1(01.01.2027) = {events.ContainsValue1(new DateTime(2027, 1, 1))}");
WriteLine($"Count = {events.Count}");

// ===================== Локальні функції =====================
static void PrintArray<T>(string title, T[] array)
{
    var parts = new string[array.Length];
    for (int i = 0; i < array.Length; i++)
        parts[i] = array[i]?.ToString() ?? "null";
    WriteLine($"{title}: [{string.Join(", ", parts)}]");
}

static void Try(string description, Action action)
{
    try
    {
        action();
        WriteLine($"  {description}: виконано");
    }
    catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException or InvalidOperationException)
    {
        WriteLine($"  {description}: {ex.GetType().Name} — {ex.Message}");
    }
}

/// <summary>Власний тип для перевірки узагальнених методів: record автоматично реалізує IEquatable.</summary>
internal record Student(string Surname, string Group);
