using BankConsole.Models;
using BankConsole.Storage;

namespace BankConsole.Services;

public class BankService
{
    private readonly DataStorage storage;
    private readonly BankData data;

    public BankService(DataStorage storage)
    {
        this.storage = storage;
        data = storage.Load();
        var balances = new Dictionary<int, decimal>();
        foreach (var a in data.Accounts)
            if (a.Number < 1001 || !balances.TryAdd(a.Number, 0) || string.IsNullOrWhiteSpace(a.Owner))
                throw new InvalidDataException("Проверьте номера счетов и владельцев.");
        foreach (var t in data.Transactions)
        {
            if (t.Time == default || t.Amount <= 0 || decimal.Round(t.Amount, 2) != t.Amount ||
                t.From == t.To || (t is Deposit && t.From != null) ||
                (t is Withdrawal && t.To != null) || (t is Transfer && (t.From == null || t.To == null)))
                throw new InvalidDataException("Неверная запись в истории.");
            if (t.From is int from && (balances[from] -= t.Amount) < 0)
                throw new InvalidDataException("В истории обнаружен отрицательный остаток.");
            if (t.To is int to) balances[to] += t.Amount;
        }
    }

    private void Add<T>(List<T> list, T item)
    {
        list.Add(item);
        try { storage.Save(data); }
        catch
        {
            list.RemoveAt(list.Count - 1);
            throw;
        }
    }

    public Account Open(string owner)
    {
        owner = owner.Replace('\u200B', ' ').Replace("\uFEFF", "").Replace("\u2060", "").Normalize();
        owner = string.Join(" ", owner.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (owner.Length > 80)
            throw new ArgumentException("ФИО должно содержать не более 80 символов.");
        if (owner.Any(char.IsDigit))
            throw new ArgumentException("Введите ФИО без цифр.");
        if (owner.Contains('\0') || owner.Contains('\uFFFD'))
            throw new ArgumentException("Терминал не распознал текст. Проверьте кодировку ввода.");
        if (!owner.Any(char.IsLetter))
            throw new ArgumentException("Введите ФИО владельца.");
        foreach (char c in owner)
            if (!char.IsLetter(c) && !" -'.’‑‐".Contains(c))
                throw new ArgumentException($"Недопустимый символ в ФИО: «{c}» (U+{(int)c:X4}).");
        int number = checked(data.Accounts.Select(a => a.Number).DefaultIfEmpty(1000).Max() + 1);
        var account = new Account(number, owner, DateTime.Now);
        Add(data.Accounts, account);
        return account;
    }

    public IEnumerable<Account> Find(string query = "") =>
        data.Accounts.Where(a => a.Owner.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || a.Number.ToString().Contains(query)).OrderBy(a => a.Number);

    public Account Get(int number) => data.Accounts.FirstOrDefault(a => a.Number == number)
        ?? throw new ArgumentException("Счёт не найден.");

    public decimal Balance(int number) => data.Transactions.Sum(t => t.Change(number));

    public void Post(int? from, int? to, decimal amount)
    {
        if (amount <= 0 || amount > 999999999.99m || decimal.Round(amount, 2) != amount)
            throw new ArgumentException("Недопустимая сумма.");
        if (from == to) throw new ArgumentException("Выберите разные счета.");
        if (to.HasValue) Get(to.Value);
        if (from.HasValue)
        {
            Get(from.Value);
            if (Balance(from.Value) < amount)
                throw new ArgumentException($"Недостаточно средств. Доступно {Balance(from.Value):N2} руб.");
        }

        DateTime now = DateTime.Now;
        Transaction operation;
        if (from == null) operation = new Deposit(now, amount, to);
        else if (to == null) operation = new Withdrawal(now, amount, from);
        else operation = new Transfer(now, amount, from, to);
        Add(data.Transactions, operation);
    }

    public IEnumerable<Transaction> History(int? number = null) =>
        data.Transactions.Where(t => number == null || t.From == number || t.To == number)
            .OrderBy(t => t.Time);

    public Statement MakeStatement(int number, DateOnly start, DateOnly end)
    {
        if (start > end) throw new ArgumentException("Дата начала позже даты окончания.");
        var account = Get(number);
        var history = History(number).ToList();
        decimal opening = history.Where(t => DateOnly.FromDateTime(t.Time) < start)
            .Sum(t => t.Change(number));
        var entries = history.Where(t => DateOnly.FromDateTime(t.Time) >= start &&
            DateOnly.FromDateTime(t.Time) <= end).ToList();
        return new Statement(account, start, end, opening, entries);
    }
}
