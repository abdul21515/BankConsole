namespace BankConsole.Models;

public record Account(int Number, string Owner, DateTime Opened)
{
    public override string ToString() => $"[№ {Number}] {Owner}";
}

public record Statement(Account Account, DateOnly Start, DateOnly End,
    decimal Opening, List<Transaction> Entries)
{
    public decimal Income => Entries.Where(t => t.To == Account.Number).Sum(t => t.Amount);
    public decimal Expense => Entries.Where(t => t.From == Account.Number).Sum(t => t.Amount);
    public decimal Closing => Opening + Income - Expense;
}
