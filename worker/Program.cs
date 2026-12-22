using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Text.Json;
using FirebirdSql.Data.FirebirdClient;

namespace Station;

record Settings(string StationId, string Database, string Login, string Password, string Url = "", string Token = "")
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
    [SupportedOSPlatform("windows")]
    public void Save(bool staged = false)
    {
        if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            throw new InvalidDataException("Для настройки службы требуются права администратора Windows.");
        if (Login.Trim().Equals("SYSDBA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Сохранение SYSDBA запрещено.");
        var acl = new DirectorySecurity();
        acl.SetAccessRuleProtection(true, false);
        foreach (var id in new[] { WellKnownSidType.BuiltinAdministratorsSid, WellKnownSidType.LocalSystemSid, WellKnownSidType.LocalServiceSid })
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(id, null),
                id == WellKnownSidType.LocalServiceSid ? FileSystemRights.Modify : FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        var dir = new DirectoryInfo(Home);
        if (!dir.Exists) dir.Create(acl);
        if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidDataException("Недопустимый каталог данных.");
        dir.SetAccessControl(acl);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(this);
        try
        {
            var path = staged ? PendingPath : ConfigPath;
            var tmp = path + "." + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tmp, ProtectedData.Protect(bytes, null, DataProtectionScope.LocalMachine));
            File.Move(tmp, path, !staged);
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
}

static class Program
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
    static Settings Ask(string station, string path)
    {
        var db = Prompt("Путь к базе на этом компьютере", path).Trim('"');
        if (!Path.IsPathFullyQualified(db) || db.StartsWith(@"\\") || !db.EndsWith(".fdb", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Нужен локальный путь к файлу .fdb.");
        return new(station, db, Prompt("Пользователь Firebird"), Secret("Пароль Firebird"));
    }
    [SupportedOSPlatform("windows")]
    static void Init()
    {
        if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            throw new InvalidDataException("Запустите Install-service.cmd от имени администратора Windows.");
        var existing = File.Exists(Settings.ConfigPath) ? Settings.Load() : null;
        var pending = File.Exists(Settings.PendingPath) ? Settings.Load(staged: true) : null;
        var station = existing?.StationId ?? pending?.StationId ?? Guid.NewGuid().ToString("N");
        if (pending != null && existing != null)
            throw new InvalidDataException("Обнаружены две конфигурации. Проверьте незавершённую установку.");
        Settings? s = null;
        if (pending != null)
        {
            Console.WriteLine($"Продолжаю настройку {pending.Login} в базе {pending.Database}.");
            try
            {
                using var test = TopazDb.Connect(pending);
                s = pending;
            }
            catch (FbException ex) when (ex.ErrorCode == 335544472)
            {
                Console.WriteLine("Предыдущий вход не подтверждён. Для повтора создания укажите SYSDBA.");
            }
        }
        else if (existing != null && Prompt($"Использовать сохранённый вход {existing.Login} в {existing.Database}? Введите YES для повтора") == "YES")
            s = existing;
        if (s == null)
        {
            Console.WriteLine("Введите пользователя чтения или SYSDBA для создания отдельного пользователя.");
            var input = Ask(station, existing?.Database ?? pending?.Database ?? Settings.DefaultDatabase);
            if ((existing != null && !string.Equals(existing.Database, input.Database, StringComparison.OrdinalIgnoreCase))
                || (pending != null && !string.Equals(pending.Database, input.Database, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Для другой базы нужна отдельная очередь.");
            if (input.Login.Equals("SYSDBA", StringComparison.OrdinalIgnoreCase))
            {
                if (existing != null)
                    throw new InvalidDataException("Уже есть настройки станции. Используйте сохранённый вход или отдельного пользователя.");
                s = ReaderSetup.Create(input, pending);
            }
            else if (pending == null) s = input;
            else throw new InvalidDataException("Для повтора создания укажите SYSDBA.");
        }
        ReaderSetup.Verify(s);
        if (existing is not null) s = s with { Url = existing.Url, Token = existing.Token };
        if (File.Exists(Settings.PendingPath))
        {
            if (s != Settings.Load(staged: true) || existing != null)
                throw new InvalidDataException("Обнаружена другая настройка. Проверьте пользователя.");
            File.Move(Settings.PendingPath, Settings.ConfigPath, false);
        }
        else s.Save();
        Console.WriteLine("Настройки сохранены. Станция " + s.StationId);
    }
    [SupportedOSPlatform("windows")]
    static void Endpoint()
    {
        var s = Settings.Load();
        Console.WriteLine("ID станции " + s.StationId + ". В очереди могут быть накопленные смены.");
        Console.WriteLine("Откройте настройки кабинета и выпустите токен для указанного ID.");
        var url = Prompt("Базовый HTTPS-адрес API или off для отключения", s.Url.Length>0 ? s.Url : CatalogTrial.Cabinet);
        if (url == "off") { (s with { Url = "", Token = "" }).Save(); return; }
        if (!DeliveryApi.ValidUrl(url)) throw new InvalidDataException("Нужен HTTPS-адрес без логина и параметров.");
        if (s.Url.Length > 0 && s.Url != url) throw new InvalidDataException("Сначала отключите прежний адрес через off.");
        var token = Secret("Токен станции");
        if (string.IsNullOrWhiteSpace(token)) throw new InvalidDataException("Не задан токен.");
        if (Prompt($"Для отправки смен и каталога на {url} введите YES") != "YES") throw new OperationCanceledException();
        (s with { Url = url, Token = token }).Save();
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

    static void Log(string text)
    {
        Console.WriteLine(text);
        try
        {
            var path = Path.Combine(Settings.Home, "worker.log");
            if (File.Exists(path) && new FileInfo(path).Length > 2_000_000) File.Move(path, path + ".old", true);
            File.AppendAllText(path, $"{DateTimeOffset.Now:O} {text}\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    [SupportedOSPlatform("windows")]
    internal static async Task Loop(Settings s, CancellationToken cancel)
    {
        using var guard = new FileStream(Path.Combine(Settings.Home, "run.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        using var state = new State(Settings.QueuePath);
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            Timeout = TimeSpan.FromSeconds(15),
            MaxResponseContentBufferSize = 512*1024
        };
        Log($"Старт. Станция {s.StationId}. API {(s.Url.Length > 0 ? "включён" : "выключен")}.");
        Writer? writer=null;
        try { writer=Writer.Load(s); }
        catch(Exception e){ Log("Запись отключена. "+Describe(e)); }
        Log(writer==null?"Режим чтения.":"Модуль записи 0.5 настроен.");
        int readErrors = 0, pushErrors = 0;
        var pushAt = DateTimeOffset.MinValue;
        var heartbeat = DateTimeOffset.MinValue;
        var catalogAt = DateTimeOffset.MinValue;
        var catalogPushAt = DateTimeOffset.MinValue;
        int catalogErrors = 0;
        while (!cancel.IsCancellationRequested)
        {
            try
            {
                using var db = TopazDb.Connect(s);
                var ids = TopazDb.Recent(db, state.Cursor(s.StationId)).Union(state.Active(s.StationId)).Order().ToArray();
                foreach (int id in ids)
                {
                    cancel.ThrowIfCancellationRequested();
                    var snap = TopazDb.Read(db, s.StationId, id);
                    if (state.Save(snap)) Log($"Смена ID {id} обновлена. Проверок {snap.Warnings.Length}.");
                }
                readErrors = 0;
                if (DateTimeOffset.UtcNow >= heartbeat)
                {
                    Log($"Чтение завершено. В очереди {state.Pending(s.StationId)}.");
                    heartbeat = DateTimeOffset.UtcNow.AddMinutes(5);
                }
            }
            catch (Exception e) when (!cancel.IsCancellationRequested) { readErrors++; Log(Describe(e)); }
            if(writer!=null && readErrors==0 && s.Url.Length>0){
                try{
                    for(int i=0;i<5;i++){
                        if(!await Writer.Poll(client,s,cancel,writer.Apply))break;
                        catalogAt=DateTimeOffset.MinValue;
                        Log("Запись подтверждена. Обновляю каталог.");
                    }
                }catch(Exception e) when(!cancel.IsCancellationRequested){ Log("Получение задания. "+Describe(e)); }
            }
            if (DateTimeOffset.UtcNow >= catalogAt)
            {
                try
                {
                    using var shop = TopazDb.Connect(s);
                    var started = DateTimeOffset.Now;
                    using var tx = TopazDb.ReadOnly(shop);
                    var json = Catalog.ShopJson(shop, tx, started, s.StationId);
                    tx.Rollback();
                    state.SaveCatalog(s.StationId, json);
                    catalogPushAt = DateTimeOffset.MinValue;
                    Log("Каталог магазина обновлён в очереди.");
                }
                catch (Exception e) when (!cancel.IsCancellationRequested) { Log("Каталог. " + Describe(e)); }
                catalogAt = DateTimeOffset.UtcNow.AddMinutes(5);
            }
            if (s.Url.Length > 0 && DateTimeOffset.UtcNow >= catalogPushAt && state.NextCatalog(s.StationId) != null)
            {
                try
                {
                    await DeliveryApi.Push(client, state, s, cancel, catalog: true);
                    catalogErrors = 0;
                    Log("Каталог принят сервером.");
                }
                catch (Exception e) when (!cancel.IsCancellationRequested)
                {
                    Log("Отправка каталога. " + Describe(e));
                    catalogPushAt = DateTimeOffset.UtcNow.AddSeconds(15 << Math.Min(++catalogErrors, 4));
                }
            }
            if (DateTimeOffset.UtcNow >= pushAt)
            {
                try { await DeliveryApi.Push(client, state, s, cancel); pushErrors = 0; }
                catch (Exception e) when (!cancel.IsCancellationRequested)
                {
                    Log(Describe(e)); pushAt = DateTimeOffset.UtcNow.AddSeconds(15 << Math.Min(++pushErrors, 5));
                }
            }
            await Task.Delay(TimeSpan.FromSeconds(Math.Clamp((catalogAt - DateTimeOffset.UtcNow).TotalSeconds, 1, 15 << Math.Min(readErrors, 4))), cancel);
        }
    }
    public static async Task<int> Main(string[] args)
    {
        if (args.FirstOrDefault() != "service") Console.OutputEncoding = Encoding.UTF8;
        try
        {
            if(args.Length==0 && OperatingSystem.IsWindows())return Installer.Menu(Init,Endpoint);
            var cmd = args.FirstOrDefault() ?? "check";
            if (cmd == "self-test") { await Checks.Run(); await TradeChecks.Run(); return 0; }
            if (cmd == "fixture" && args.Length == 3) { Checks.Fixture(args[1], int.Parse(args[2])); return 0; }
            if (cmd == "test-demo")
            {
                Console.WriteLine("Проверка связи на вымышленных товарах. Введите одноразовый код.");
                await CatalogTrial.Send(Checks.Demo(), Console.IsInputRedirected ? Console.ReadLine() ?? "" : Secret("Код"), true);
                return 0;
            }
            if (!OperatingSystem.IsWindows()) throw new InvalidDataException("Для запуска на станции требуется Windows.");
            if (cmd == "service") { ServiceBase.Run(new StationService()); return 0; }
            if (cmd == "test-send")
            {
                Console.WriteLine("Тест без установки службы. Firebird открывается только для чтения.");
                Console.WriteLine("Будет отправлен один снимок магазина на " + CatalogTrial.Cabinet);
                Console.WriteLine("В пакет входят товары, штрихкоды, цены и остатки. Пароль остаётся на компьютере.");
                string json;
                {
                    var s = Ask(Guid.NewGuid().ToString("N"), Settings.DefaultDatabase);
                    using var db = TopazDb.Connect(s);
                    var started = DateTimeOffset.Now;
                    using var tx = TopazDb.ReadOnly(db);
                    json = Catalog.ShopJson(db, tx, started, s.StationId);
                    tx.Rollback();
                }
                using var packet = JsonDocument.Parse(json);
                var tables = packet.RootElement.GetProperty("tables");
                Console.WriteLine($"Прочитано карточек {tables.GetProperty("dcItems").GetArrayLength()}, строк цен {tables.GetProperty("dcItemPrices").GetArrayLength()}.");
                Console.WriteLine("Откройте " + CatalogTrial.Cabinet + "/#settings и нажмите «Получить код».");
                Console.WriteLine("Для разовой проверки вставьте код и нажмите Enter. Esc отменяет отправку.");
                await CatalogTrial.Send(json, Secret("Одноразовый код"));
                return 0;
            }
            if (cmd == "export-catalog")
            {
                Console.WriteLine("Выгрузка справочников и сверка остатков. Только чтение. Пароль не сохраняется. Отправки на сервер нет.");
                var s = Ask("local", Settings.DefaultDatabase);
                using var db = TopazDb.Connect(s);
                var started = DateTimeOffset.Now;
                using var tx = TopazDb.ReadOnly(db);
                var catalog = Catalog.Read(db, tx, started);
                tx.Rollback();
                catalog.Save();
                return 0;
            }
            if (cmd == "check")
            {
                Console.WriteLine("Проверка без сохранения пароля, установки службы и отправки данных.");
                var s = Ask("local", Settings.DefaultDatabase);
                using var db = TopazDb.Connect(s);
                var ids = args.Length > 1 ? args.Skip(1).Select(int.Parse).ToArray() : new[] { 289, 250 };
                var report = new StringBuilder();
                foreach (var id in ids)
                {
                    Console.WriteLine($"Читаю смену ID {id}...");
                    var snap = TopazDb.Read(db, s.StationId, id);
                    report.AppendLine(snap.Report());
                    Console.WriteLine(snap.Report());
                }
                var file = Path.GetFullPath($"report-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");
                File.WriteAllText(file, report.ToString(), new UTF8Encoding(true));
                Console.WriteLine("Отчёт: " + file);
                return 0;
            }
            if (cmd == "init") { Init(); return 0; }
            if (cmd == "refresh" && args.Length > 1)
            {
                var cfg = Settings.Load();
                using var guard = new FileStream(Path.Combine(Settings.Home, "run.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                using var q = new State(Settings.QueuePath);
                using var cn = TopazDb.Connect(cfg);
                foreach (var id in args.Skip(1).Select(int.Parse))
                {
                    if (q.Cursor(cfg.StationId) is not int latest || id > latest)
                        throw new InvalidDataException("Сначала дайте службе загрузить последние смены.");
                    var snapshot = TopazDb.Read(cn, cfg.StationId, id);
                    q.Save(snapshot); Console.WriteLine(snapshot.Report());
                }
                return 0;
            }
            if (cmd == "connect") { ServiceSetup.Connect(Endpoint); return 0; }
            if (cmd == "update") { ServiceSetup.Update(); return 0; }
            if (cmd == "endpoint") { Endpoint(); return 0; }
            if (cmd == "status") { var station = Settings.Load().StationId; using var db = new State(Settings.QueuePath); Console.Write(db.Summary(station)); return 0; }
            if (cmd == "run")
            {
                using var stop = new CancellationTokenSource();
                Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
                await Loop(Settings.Load(), stop.Token); return 0;
            }
            throw new InvalidDataException("Режимы: export-catalog, check [ID...], init, run, status, refresh ID, service, endpoint, self-test.");
        }
        catch (OperationCanceledException e) when (e is not TaskCanceledException) { return 2; }
        catch (Exception ex) { Console.Error.WriteLine(Describe(ex)); return 1; }
    }
}

[SupportedOSPlatform("windows")]
sealed class StationService : ServiceBase
{
    readonly CancellationTokenSource stop = new();
    Task? work;
    public StationService() { ServiceName = "TopazStationWorker"; AutoLog = false; CanShutdown = true; }
    protected override void OnStart(string[] args)
    {
        var settings = Settings.Load();
        work = Task.Run(async () =>
        {
            try { await Program.Loop(settings, stop.Token); }
            catch (Exception) when (stop.IsCancellationRequested) { }
            catch (Exception) { Environment.Exit(1); }
        });
    }
    protected override void OnShutdown() => OnStop();
    protected override void OnStop() { stop.Cancel(); RequestAdditionalTime(30000); work?.Wait(TimeSpan.FromSeconds(25)); }
}
