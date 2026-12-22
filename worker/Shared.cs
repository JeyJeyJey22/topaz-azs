using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FirebirdSql.Data.FirebirdClient;

namespace Station;

partial record Settings(string StationId, string Database, string Login, string Password, string Url = "", string Token = "")
{
    public const string DefaultDatabase = @"C:\Program Files (x86)\TopazAZS-3.15.19.11369\TopazAZS.fdb";
    public static string Home => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "TopazStationWorker");
    public static string ConfigPath => Path.Combine(Home, "settings.dpapi");
    public static string PendingPath => Path.Combine(Home, "reader-pending.dpapi");
    public static string QueuePath => Path.Combine(Home, "station.db");

    [SupportedOSPlatform("windows")]
    public static Settings Load(bool staged = false)
    {
        var bytes = ProtectedData.Unprotect(File.ReadAllBytes(staged ? PendingPath : ConfigPath), null, DataProtectionScope.LocalMachine);
        try { return JsonSerializer.Deserialize<Settings>(bytes) ?? throw new InvalidDataException("Проверьте конфигурацию."); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
    public static string RefreshPath=>Path.Combine(Home,"catalog.refresh");
}

static partial class Program
{
    internal static string Prompt(string label, string fallback = "")
    {
        Console.Write(label + (fallback.Length > 0 ? $" [{fallback}]" : "") + ": ");
        var v = Console.ReadLine()?.Trim() ?? throw new OperationCanceledException();
        return v.Length > 0 ? v : fallback;
    }
    internal static string Secret(string label)
    {
        Console.Write(label + " (ввод скрыт): ");
        var v = new StringBuilder();
        while (true)
        {
            var k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return v.ToString(); }
            if (k.Key == ConsoleKey.Escape) throw new OperationCanceledException();
            if (k.Key == ConsoleKey.Backspace) { if (v.Length > 0) v.Length--; continue; }
            if (!char.IsControl(k.KeyChar)) v.Append(k.KeyChar);
        }
    }
    internal static string Describe(Exception e) => e switch
    {
        FbException f => $"Firebird, код {f.ErrorCode}. Проверьте вход, доступ SELECT и версию схемы.",
        InvalidDataException => e.Message,
        TaskCanceledException => "Время ожидания истекло. Проверьте результат в кабинете.",
        HttpRequestException h => $"API недоступен или вернул ошибку {h.StatusCode}.",
        UnauthorizedAccessException => "Нет доступа к локальному каталогу.",
        Microsoft.Data.Sqlite.SqliteException sq => $"SQLite, код {sq.SqliteErrorCode}. Проверьте доступ и место на диске.",
        _ => e.GetType().Name
    };

    internal static void Require(bool ok,string reason)
    {
        if(!ok)throw new InvalidDataException(reason);
    }
}

static partial class TopazDb
{
    internal static FbConnection Connect(Settings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Login) || string.IsNullOrEmpty(settings.Password))
            throw new InvalidDataException("Пустые учётные данные.");
        var cs = new FbConnectionStringBuilder
        {
            DataSource = "127.0.0.1",
            Port = 3050,
            Database = settings.Database,
            UserID = settings.Login,
            Password = settings.Password,
            Pooling = false,
            Charset = "UTF8",
            Dialect = 3,
            ConnectionTimeout = 8,
            CommandTimeout = 20
        };
        var connection = new FbConnection(cs.ConnectionString);
        try { connection.Open(); return connection; }
        catch { connection.Dispose(); throw; }
    }

    internal static FbTransaction ReadOnly(FbConnection db) =>
        db.BeginTransaction(new FbTransactionOptions
        {
            TransactionBehavior =
             FbTransactionBehavior.Read | FbTransactionBehavior.Concurrency | FbTransactionBehavior.NoWait
        });

}

static partial class DeliveryApi
{
    // Existing stations may still use the original cabinet address.
    internal static bool ValidUrl(string url) =>
        new[] { "https://azs.solo-gsm.ru", "https://azs.168-222-140-255.sslip.io" }
            .Any(origin => string.Equals(url, origin, StringComparison.OrdinalIgnoreCase)
                || string.Equals(url, origin + "/", StringComparison.OrdinalIgnoreCase));
}
