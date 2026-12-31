using System.Globalization;
using System.Text.RegularExpressions;

namespace BankConsole.UI;

public static class InputHelper
{
    public static string Read(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
    }

    public static int Number(string prompt)
    {
        if (int.TryParse(Read(prompt), out int number) && number > 0) return number;
        throw new ArgumentException("Введите номер счёта цифрами.");
    }

    public static decimal Money()
    {
        string text = Read("Введите сумму в рублях: ").Replace(',', '.');
        if (Regex.IsMatch(text, @"^[0-9]+(\.[0-9]{1,2})?$") &&
            decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
                out decimal value) && value > 0 && value <= 999999999.99m)
            return value;
        throw new ArgumentException("Введите от 0,01 до 999999999,99 руб. без пробелов, например 250,50.");
    }

    public static DateOnly Date(string label, DateOnly fallback)
    {
        string text = Read($"{label} (дд.мм.гггг, Enter — {fallback:dd.MM.yyyy}): ");
        if (text == "") return fallback;
        if (DateOnly.TryParseExact(text, "dd.MM.yyyy", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date)) return date;
        throw new ArgumentException("Проверьте дату. Пример ввода — 01.12.2026.");
    }

    public static void Message(string text, ConsoleColor color)
    {
        if (!Console.IsOutputRedirected) Console.ForegroundColor = color;
        Console.WriteLine(text);
        if (!Console.IsOutputRedirected) Console.ResetColor();
    }
}
