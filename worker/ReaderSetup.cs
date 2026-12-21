using FirebirdSql.Data.FirebirdClient;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Station;

static class ReaderSetup
{
    // Quote the case-sensitive relation names in the station's Firebird schema.
    internal static readonly string[] Tables =
    [
        "sysSessions", "flOrders", "dcPaymentModes", "dcAgents", "rgDebts", "rgCashes",
        "rgFuels", "flSesTanks", "flRecepts", "trFastTradeH", "trFastTradeD",
        "dcItems", "dcItemsGrps", "dcUnits", "dcItemCodes", "dcPrices", "dcItemPrices",
        "dcStorages", "rgItemRests", "rgItemRestsChange"
    ];

    internal static Settings NewAccount(string station, string database) =>
        new(station, database, "AZS_RO_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6)),
            RandomNumberGenerator.GetString("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-", 8));

    // Firebird 2.5 DDL cannot bind a username or password as a query parameter.
    // Accept only the generated identifier and password alphabet, even on a retry.
    internal static IEnumerable<string> Commands(Settings reader)
    {
        if (!Regex.IsMatch(reader.Login, @"\AAZS_RO_[A-F0-9]{12}\z") ||
            !Regex.IsMatch(reader.Password, @"\A[A-Za-z0-9_-]{8}\z"))
            throw new InvalidDataException("Проверьте настройки служебного пользователя.");
        yield return $"CREATE USER {reader.Login} PASSWORD '{reader.Password}'";
        foreach (var table in Tables)
            yield return $"GRANT SELECT ON TABLE \"{table}\" TO USER {reader.Login}";
    }

    static string Identity(FbConnection db)
    {
        using var tx = TopazDb.ReadOnly(db);
        using var cmd = new FbCommand("SELECT CURRENT_USER FROM RDB$DATABASE", db, tx);
        var name = Convert.ToString(cmd.ExecuteScalar())?.Trim();
        tx.Rollback();
        return !string.IsNullOrEmpty(name) ? name : throw new InvalidDataException("Не удалось определить пользователя Firebird.");
    }

    internal static void Verify(Settings settings)
    {
        using var db = TopazDb.Connect(settings);
        var name = Identity(db);
        if (name.Equals("SYSDBA", StringComparison.OrdinalIgnoreCase) ||
            !name.Equals(settings.Login, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Для работы службы требуется отдельный пользователь Firebird.");
        Console.WriteLine($"Проверяю чтение смен под именем {name}.");
        var ids = TopazDb.Recent(db, null);
        if (ids.Length == 0) throw new InvalidDataException("В базе нет смен. Проверьте путь к базе ТОПАЗа.");
        Console.WriteLine(TopazDb.Read(db, settings.StationId, ids.Last()).Report());
        using var tx = TopazDb.ReadOnly(db);
        _ = Catalog.ShopJson(db, tx, DateTimeOffset.Now, settings.StationId);
        tx.Rollback();
        Console.WriteLine("Чтение магазина проверено.");
    }

    [SupportedOSPlatform("windows")]
    internal static Settings Create(Settings admin, Settings? pending)
    {
        var reader = pending ?? NewAccount(admin.StationId, admin.Database);
        using var db = TopazDb.Connect(admin);
        if (!Identity(db).Equals("SYSDBA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Для создания нового пользователя требуется SYSDBA.");
        using (var preflight = TopazDb.ReadOnly(db))
        {
            foreach (var table in Tables)
            {
                using var check = new FbCommand($"SELECT 1 FROM \"{table}\" WHERE 1=0", db, preflight);
                check.ExecuteScalar();
            }
            preflight.Rollback();
        }
        Console.WriteLine("База на этом компьютере — " + admin.Database);
        Console.WriteLine($"Создать пользователя Firebird {reader.Login} и выдать SELECT на {Tables.Length} таблиц ТОПАЗа?");
        Console.WriteLine("Пароль SYSDBA не меняется и не сохраняется. Служба получит отдельный пароль.");
        Console.Write("Для создания введите YES, для отмены нажмите Enter: ");
        if (Console.ReadLine()?.Trim() != "YES") throw new OperationCanceledException();

        using (var tx = db.BeginTransaction(new FbTransactionOptions {
            TransactionBehavior = FbTransactionBehavior.Write | FbTransactionBehavior.Concurrency | FbTransactionBehavior.NoWait
        }))
        {
            int step = 0;
            foreach (var sql in Commands(reader))
            {
                try
                {
                    using var cmd = new FbCommand(sql, db, tx);
                    cmd.ExecuteNonQuery();
                }
                catch (FbException)
                {
                    Console.Error.WriteLine(step == 0 ? "Не удалось создать нового пользователя." :
                        "Не удалось выдать SELECT на " + Tables[step-1] + ".");
                    throw;
                }
                step++;
            }
            // Persist only the generated credentials, before committing. A crash or
            // failed post-commit check can then be resumed without another account.
            if (pending == null) reader.Save(staged: true);
            tx.Commit();
        }
        Console.WriteLine("Создан пользователь " + reader.Login + ". Проверяю доступ.");
        return reader;
    }
}
