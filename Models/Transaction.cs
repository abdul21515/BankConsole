using System.Text.Json.Serialization;

namespace BankConsole.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "Type")]
[JsonDerivedType(typeof(Deposit), "Пополнение")]
[JsonDerivedType(typeof(Withdrawal), "Снятие")]
[JsonDerivedType(typeof(Transfer), "Перевод")]
public abstract record Transaction(DateTime Time, decimal Amount, int? From, int? To)
{
    public abstract string Describe(int? account);
    public decimal Change(int number)
    {
        if (From == number) return -Amount;
        if (To == number) return Amount;
        return 0;
    }
}

public record Deposit(DateTime Time, decimal Amount, int? To)
    : Transaction(Time, Amount, null, To)
{
    public override string Describe(int? account) => $"Пополнение счёта № {To}";
}

public record Withdrawal(DateTime Time, decimal Amount, int? From)
    : Transaction(Time, Amount, From, null)
{
    public override string Describe(int? account) => $"Снятие со счёта № {From}";
}

public record Transfer(DateTime Time, decimal Amount, int? From, int? To)
    : Transaction(Time, Amount, From, To)
{
    public override string Describe(int? account)
    {
        if (account == From) return $"Перевод на № {To}";
        if (account == To) return $"Перевод с № {From}";
        return $"Перевод № {From} → № {To}";
    }
}
