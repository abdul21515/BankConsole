using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using BankConsole.Models;

namespace BankConsole.Storage;

public class BankData
{
    public required List<Account> Accounts { get; init; }
    public required List<Transaction> Transactions { get; init; }
}

public sealed class DataStorage(string path) : IDisposable
{
    private readonly FileStream fileLock = File.Open(path + ".lock",
        FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    private readonly JsonSerializerOptions options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
    };

    public BankData Load()
    {
        if (!File.Exists(path)) return new BankData { Accounts = [], Transactions = [] };
        return JsonSerializer.Deserialize<BankData>(File.ReadAllText(path), options)
            ?? throw new InvalidDataException("Пустой файл данных.");
    }

    public void Save(BankData data)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(data, options));
        File.Move(temp, path, true);
    }

    public void Dispose() => fileLock.Dispose();
}
