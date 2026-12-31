using BankConsole.Models;
using BankConsole.Services;
using static BankConsole.UI.InputHelper;

namespace BankConsole.UI;

public class ConsoleMenu(BankService bank)
{
    private enum Step
    {
        Main, Open, List, Search, Deposit, Withdraw, Transfer, History,
        AllHistory, Statement, Summary, Balance, Select, Save, Exit
    }

    private Account? current;
    private List<string> statement = [];

    private static Step Next(params (string Label, Step Action)[] options)
    {
        Console.WriteLine();
        for (int i = 0; i < options.Length; i++)
            Console.WriteLine($"{i + 1}. {options[i].Label}");
        Console.WriteLine($"{options.Length + 1}. В главное меню");
        while (true)
        {
            if (int.TryParse(Read("Что сделать дальше? "), out int n))
            {
                if (n == options.Length + 1) return Step.Main;
                if (n >= 1 && n <= options.Length) return options[n - 1].Action;
            }
            Console.WriteLine($"Выберите пункт от 1 до {options.Length + 1}.");
        }
    }

    private static Step AccountActions() => Next(
        ("Пополнить счёт", Step.Deposit), ("Снять деньги", Step.Withdraw),
        ("Перевести деньги", Step.Transfer));

    public void Run()
    {
        Message("============ СИСТЕМА УЧЁТА БАНКОВСКИХ СЧЕТОВ ============", ConsoleColor.Cyan);
        Step step = Step.Main;
        while (step != Step.Exit)
        {
            Console.WriteLine();
            try { step = Perform(step); }
            catch (ArgumentException ex)
            {
                Message(ex.Message, ConsoleColor.Red);
                step = step == Step.Open ? Next(("Исправить ФИО", Step.Open)) : current == null
                    ? Next(("Повторить ввод", step), ("Открыть счёт", Step.Open))
                    : Next(("Повторить ввод", step), ("Баланс и операции", Step.Balance),
                           ("Выбрать другой счёт", Step.Select));
            }
            catch (Exception ex) when (ex is not EndOfStreamException &&
                                       ex is IOException or UnauthorizedAccessException)
            {
                Message("Ошибка записи файла. " + ex.Message, ConsoleColor.Red);
                step = Next(("Повторить попытку", step));
            }
        }
    }

    private Step Perform(Step step)
    {
        switch (step)
        {
            case Step.Main:
                current = null;
                return MainMenu();
            case Step.Open:
                current = bank.Open(Read("Введите ФИО владельца: "));
                Message($"Открыт счёт {current}. Баланс 0,00 руб.", ConsoleColor.Green);
                return AccountActions();
            case Step.List:
            case Step.Search:
                current = null;
                if (!bank.Find().Any()) return NoAccounts();
                string query = step == Step.Search ? Read("ФИО, часть имени или номер: ") : "";
                var matches = bank.Find(query).ToList();
                if (matches.Count == 0)
                {
                    Console.WriteLine("Совпадений нет.");
                    return Next(("Искать снова", Step.Search), ("Все счета", Step.List),
                                ("Открыть счёт", Step.Open));
                }
                foreach (var a in matches)
                    Console.WriteLine($"{a} | Открыт {a.Opened:dd.MM.yyyy} | {bank.Balance(a.Number):N2} руб.");
                if (step == Step.Search && matches.Count == 1)
                {
                    current = matches[0];
                    return Next(("Операции по счёту", Step.Balance), ("История счёта", Step.History),
                                ("Новый поиск", Step.Search));
                }
                return Next(("Выбрать счёт по номеру", Step.Select), ("Поиск по счетам", Step.Search),
                            ("Открыть новый счёт", Step.Open));
            case Step.Select:
                current = null;
                return PickAccount();
            case Step.AllHistory:
                current = null;
                PrintHistory(null);
                return Next(("История одного счёта", Step.History), ("Выписка по счёту", Step.Statement),
                            ("Сводка по всем счетам", Step.Summary));
            case Step.Summary:
                current = null;
                Summary();
                return Next(("Список счетов", Step.List), ("Общая история", Step.AllHistory),
                            ("Выписка по счёту", Step.Statement));
        }

        if (current == null)
        {
            if (!bank.Find().Any()) return NoAccounts();
            foreach (var a in bank.Find()) ShowBalance(a);
            current = bank.Get(Number("Введите номер счёта: "));
        }
        switch (step)
        {
            case Step.Balance:
                ShowBalance(current);
                return AccountActions();
            case Step.Deposit:
                Operate(step, current);
                return Next(("Перевести деньги", Step.Transfer), ("Снять деньги", Step.Withdraw),
                            ("История счёта", Step.History));
            case Step.Withdraw:
                Operate(step, current);
                return Next(("Пополнить счёт", Step.Deposit), ("Снять ещё", Step.Withdraw),
                            ("История счёта", Step.History));
            case Step.Transfer:
                if (bank.Find().Count() < 2)
                {
                    Console.WriteLine("Для перевода нужен второй счёт.");
                    return Next(("Открыть второй счёт", Step.Open), ("Баланс и операции", Step.Balance));
                }
                Operate(step, current);
                return Next(("Ещё один перевод", Step.Transfer), ("История отправителя", Step.History),
                            ("Выписка отправителя", Step.Statement));
            case Step.History:
                PrintHistory(current.Number);
                return Next(("Выписка за период", Step.Statement), ("Баланс и операции", Step.Balance),
                            ("Общая история", Step.AllHistory));
            case Step.Statement:
                ShowStatement(current);
                return Next(("Сохранить выписку в TXT", Step.Save), ("Изменить период", Step.Statement),
                            ("История счёта", Step.History));
            case Step.Save:
                SaveStatement(current);
                return Next(("Выписка за другой период", Step.Statement), ("История счёта", Step.History),
                            ("Баланс и операции", Step.Balance));
            default: return Step.Main;
        }
    }

    private static Step NoAccounts()
    {
        Console.WriteLine("Счетов пока нет.");
        return Next(("Открыть счёт", Step.Open));
    }

    private Step PickAccount()
    {
        if (!bank.Find().Any()) return NoAccounts();
        foreach (var a in bank.Find()) ShowBalance(a);
        current = bank.Get(Number("Введите номер счёта: "));
        return Step.Balance;
    }

    private static Step MainMenu()
    {
            Console.WriteLine("""
             1. Открыть счёт                 6. Перевести деньги
             2. Список счетов                7. История по счёту
             3. Найти счёт                   8. Общая история
             4. Пополнить счёт               9. Выписка за период
             5. Снять деньги                10. Сводка по всем счетам
             0. Выход
            ---------------------------------------------------------
            """);
        while (true)
        {
            if (int.TryParse(Read("Выберите действие: "), out int n) && n >= 0 && n <= 10)
                return n == 0 ? Step.Exit : (Step)n;
            Console.WriteLine("Выберите пункт от 0 до 10.");
        }
    }

    private void ShowBalance(Account a) =>
        Console.WriteLine($"{a} | Баланс: {bank.Balance(a.Number):N2} руб.");

    private void Operate(Step choice, Account a)
    {
        string title = choice switch { Step.Deposit => "Пополнение", Step.Withdraw => "Снятие", _ => "Перевод" };
        Console.WriteLine($"--- {title} ---");
        ShowBalance(a);
        int? from = choice == Step.Deposit ? null : a.Number;
        int? to = choice == Step.Withdraw ? null : a.Number;
        if (choice == Step.Transfer)
        {
            foreach (var other in bank.Find().Where(x => x.Number != a.Number)) Console.WriteLine(other);
            var receiver = bank.Get(Number("Введите номер счёта получателя: "));
            if (receiver.Number == a.Number) throw new ArgumentException("Выберите разные счета.");
            Console.WriteLine($"Получатель: {receiver}");
            to = receiver.Number;
        }
        decimal amount = Money();
        bank.Post(from, to, amount);
        Message($"Операция «{title}» выполнена. Сумма {amount:N2} руб.", ConsoleColor.Green);
        ShowBalance(a);
        if (choice == Step.Transfer) ShowBalance(bank.Get(to!.Value));
    }

    private static string Line(Transaction t, int? number)
    {
        decimal amount = number.HasValue ? t.Change(number.Value) : t.Amount;
        string sign = number.HasValue && amount > 0 ? "+" : "";
        return $"{t.Time:dd.MM.yyyy HH:mm:ss} | {t.Describe(number)} | {sign}{amount:N2} руб.";
    }

    private void PrintHistory(int? number)
    {
        Console.WriteLine(number == null ? "--- Общая история ---" : $"--- История счёта № {number} ---");
        var history = bank.History(number).Reverse().ToList();
        if (history.Count == 0) Console.WriteLine("Операций пока нет.");
        foreach (var t in history) Console.WriteLine(Line(t, number));
    }

    private void ShowStatement(Account account)
    {
        Console.WriteLine($"Выписка по счёту {account}");
        DateOnly start = Date("Начало периода", DateOnly.FromDateTime(account.Opened));
        DateOnly end = Date("Конец периода", DateOnly.FromDateTime(DateTime.Today));
        var s = bank.MakeStatement(account.Number, start, end);
        var lines = new List<string>
        {
            $"ВЫПИСКА ПО СЧЁТУ {account}",
            $"Период с {s.Start:dd.MM.yyyy} по {s.End:dd.MM.yyyy}",
            $"Начальный остаток: {s.Opening:N2} руб."
        };
        if (s.Entries.Count == 0) lines.Add("За период операций нет.");
        foreach (var t in s.Entries) lines.Add(Line(t, account.Number));
        lines.Add($"Поступило: {s.Income:N2} руб.");
        lines.Add($"Списано: {s.Expense:N2} руб.");
        lines.Add($"Конечный остаток: {s.Closing:N2} руб.");
        Console.WriteLine(string.Join(Environment.NewLine, lines));
        statement = lines;
    }

    private void SaveStatement(Account account)
    {
        Directory.CreateDirectory("Statements");
        string path = Path.Combine("Statements", $"Выписка_{account.Number}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.txt");
        File.WriteAllLines(path, statement);
        Message("Сохранено в " + Path.GetFullPath(path), ConsoleColor.Green);
    }

    private void Summary()
    {
        var accounts = bank.Find().ToList();
        var history = bank.History().ToList();
        Console.WriteLine("--- Сводка по всем счетам ---");
        Console.WriteLine($"Счетов: {accounts.Count} | Операций: {history.Count}");
        Console.WriteLine($"Пополнения: {history.OfType<Deposit>().Sum(t => t.Amount):N2} руб.");
        Console.WriteLine($"Снятия: {history.OfType<Withdrawal>().Sum(t => t.Amount):N2} руб.");
        Console.WriteLine($"Внутренние переводы: {history.OfType<Transfer>().Sum(t => t.Amount):N2} руб.");
        Console.WriteLine($"Общий остаток: {accounts.Sum(a => bank.Balance(a.Number)):N2} руб.");
    }
}
