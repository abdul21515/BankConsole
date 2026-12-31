using System.Globalization;
using System.Text;
using BankConsole.Services;
using BankConsole.Storage;
using BankConsole.UI;

// В терминале Windows читаем символы напрямую через Unicode.
Console.InputEncoding = OperatingSystem.IsWindows() && !Console.IsInputRedirected
    ? Encoding.Unicode
    : new UTF8Encoding(false);
Console.OutputEncoding = new UTF8Encoding(false);
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

try
{
    using var storage = new DataStorage("bank_data.json");
    var bank = new BankService(storage);
    new ConsoleMenu(bank).Run();
}
catch (EndOfStreamException) { }
catch (Exception error)
{
    Console.WriteLine("Не удалось открыть данные. Проверьте файл и закройте другие копии программы.");
    Console.WriteLine(error.Message);
    Environment.ExitCode = 1;
}
