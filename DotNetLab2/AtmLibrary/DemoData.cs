namespace AtmLibrary;

/// <summary>Демонстраційні дані: банк, картки клієнтів і банкомати.</summary>
public static class DemoData
{
    public static Bank CreateBank()
    {
        var bank = new Bank("ЖитомирБанк");

        bank.AddAccount(new Account("4149 6090 1234 5678", "Лоскучерявий Дмитро", "1111", 15_000m));
        bank.AddAccount(new Account("5168 7450 0000 0001", "Коваленко Олена", "2222", 3_250.50m));
        bank.AddAccount(new Account("4441 1144 2233 4455", "Шевчук Тарас", "3333", 500m));
        bank.AddAccount(new Account("5375 4141 9999 0000", "Бондар Ірина", "4444", 120_000m));

        bank.AddAtm("ATM-ZT-001", "м. Житомир, вул. Чуднівська, 103 (Житомирська політехніка)", 50_000m);
        bank.AddAtm("ATM-ZT-002", "м. Житомир, вул. Київська, 77 (ТРЦ «Глобал»)", 20_000m);

        return bank;
    }
}
