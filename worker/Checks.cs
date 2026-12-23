using Microsoft.Data.Sqlite;
using System.Net;
using System.Text.Json;

namespace Station;

static class Checks
{
    internal static string Demo() => JsonSerializer.Serialize(new
    {
        schema = 1, stationId = Guid.NewGuid().ToString("N"), captured = DateTimeOffset.Now,
        tables = new {
            dcItems = new[] {new {ItemID=1, Name="Вода (пример)", ItemCode="00123", UnitID=1},new {ItemID=2, Name="Сок (пример)", ItemCode="00456", UnitID=1}},
            dcItemsGrps = Array.Empty<int>(), dcUnits = new[] {new {UnitID=1,Name="шт."}},
            dcItemCodes = new[] {new {ItemCodeID=1, ItemID=2,ItemCode="00078"}},
            dcPrices = new[] {new {PriceID=1,Name="Розница"}},
            dcItemPrices = new[] {new {ItemPriceID=1, ItemID=1,PriceID=1,Value=30.25m},new {ItemPriceID=2, ItemID=2,PriceID=1,Value=54.50m}},
            dcStorages = new[] {new {StorageID=1,Name="Тестовый склад"}},
            rgItemRests = new[] {new {StorageID=1,ItemID=1,QuantitySum=10},new {StorageID=1,ItemID=2,QuantitySum=17}},
            rgItemRestsChange = new[] {new {StorageID=1,ItemID=1,QuantitySum=-0.125m}}
        }
    });
    static void Check(bool test, string name)
    {
        if (!test) throw new InvalidDataException("FAIL: " + name);
        Console.WriteLine("OK " + name);
    }
    internal static void Fixture(string file, int id)
    {
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = file, Mode = SqliteOpenMode.ReadOnly }.ConnectionString);
        db.Open();
        using var tx = db.BeginTransaction(deferred: true);
        if (id == -1)
        {
            Console.Write(Catalog.ShopJson(db, tx, DateTimeOffset.UtcNow, "0123456789abcdef0123456789abcdef"));
            tx.Rollback();
            return;
        }
        if (id == 0)
        {
            var catalog = Catalog.Read(db, tx, DateTimeOffset.Now);
            tx.Rollback();
            catalog.Save();
            return;
        }
        var snap = Snapshot.Build("fixture", new StationReader(db, tx).Read(id));
        tx.Rollback();
        Console.WriteLine(JsonSerializer.Serialize(snap, Snapshot.Json));
    }
    sealed class FakeApi : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken cancel)
        {
            var key = req.Headers.GetValues("Idempotency-Key").Single();
            if (req.RequestUri!.AbsolutePath.EndsWith("/catalog"))
            {
                var rev = req.Headers.GetValues("X-Catalog-Revision").Single();
                Check(key == "demo-catalog-" + rev && req.Method == HttpMethod.Put &&
                    req.Headers.Authorization!.Parameter == "test" && req.RequestUri.AbsolutePath == "/v1/stations/demo/catalog", "PUT catalog");
                var reply = new HttpResponseMessage(HttpStatusCode.NoContent);
                reply.Headers.Add("X-Ack-Key", ++Calls == 1 ? "wrong" : key);
                return Task.FromResult(reply);
            }
            Check(req.Method == HttpMethod.Put && req.RequestUri!.AbsolutePath == "/v1/stations/demo/shifts/12"
                && req.Headers.Authorization!.Parameter == "test", "PUT + auth");
            Calls++;
            if (Calls == 1) throw new HttpRequestException();
            var res = new HttpResponseMessage(HttpStatusCode.OK);
            res.Headers.Add("X-Ack-Key", Calls == 2 ? "wrong" : key);
            return Task.FromResult(res);
        }
    }
    public static async Task Run()
    {
        var root = Directory.CreateTempSubdirectory("station-setup-");
        try
        {
            var dir = new DirectoryInfo(Path.Combine(root.FullName, "data"));
            Check(!dir.Exists, "первичная установка без папки данных");
            Directory.CreateDirectory(dir.FullName);
            Settings.ValidateDirectory(dir);
            Check(dir.Exists, "проверка новой папки после создания");
            if (!OperatingSystem.IsWindows())
            {
                var link = Directory.CreateSymbolicLink(Path.Combine(root.FullName, "link"), dir.FullName);
                bool refused = false;
                try { Settings.ValidateDirectory(new DirectoryInfo(link.FullName)); }
                catch (InvalidDataException) { refused = true; }
                Check(refused, "отказ от перенаправленной папки данных");
            }
        }
        finally { root.Delete(true); }
        var reader = ReaderSetup.NewAccount("s", "test.fdb");
        var statements = ReaderSetup.Commands(reader).ToArray();
        Check(statements.Length == 21 && statements[0] == $"CREATE USER {reader.Login} PASSWORD '{reader.Password}'"
            && reader.Login.StartsWith("AZS_RO_") && reader.Password.Length == 8
            && reader.Token == "" && reader.Url == "" && ReaderSetup.Tables.Distinct().Count() == 20
            && statements.Skip(1).SequenceEqual(ReaderSetup.Tables.Select(t => $"GRANT SELECT ON TABLE \"{t}\" TO USER {reader.Login}")),
            "создание отдельного пользователя и только SELECT");
        foreach (var other in new[] { reader with { Login = "SYSDBA" }, reader with { Password = "bad'pass" } })
        {
            bool refused = false;
            try { ReaderSetup.Commands(other).ToArray(); }
            catch (InvalidDataException) { refused = true; }
            Check(refused, "отклонены неподходящие параметры создания");
        }
        var time = new DateTime(2026, 1, 1);
        var f = new Fuel(1, 1, time, 1, 1, 1, 105, "Ведомость", 0, 10, 10, 10, 100, 100, 0, 0, 0, 5);
        var g = f with { Id = 2, Mode = 104, ModeName = "Без чека", CashField = 101, AgentPartnerId = null };
        var shift = new Shift(12, 1, time, time.AddHours(1), 0, 0);
        var data = new Source(shift, [f, g], [new(1, 1, 5, 100)], [],
            [new(1, 6, 1, 1, 1, -10), new(2, 6, 2, 1, 1, -10)],
            [new(1, 1, "test", 100, 0, 20, null, 0, 0, 0, 0)], [], [], []);
        var v = Snapshot.Build("demo", data);
        Check(v.StatementCharges.Single() is { PartnerId: 5, State: "matched", Amount: 100 }
            && v.FuelGroups.Single(x => x.Mode == 104).Amount == 100, "105 vs 104");
        Charge Inspect(Source src) => Snapshot.Build("demo", src).StatementCharges.Single();
        Check(Inspect(data with { DebtRows = [] }).Reason == "agent_only", "нет строки в регистре");
        Check(Inspect(data with { DebtRows = [], Fuel = [f with { AgentPartnerId = null }] }).Reason == "missing_partner", "нет контрагента");
        Check(Inspect(data with { DebtRows = [new(7, 1, 5, -100)] }).State == "review", "знак долга");
        Check(Inspect(data with { DebtRows = [new(7, 1, 5, 50), new(9, 1, 5, 50)] }).State == "review", "несколько движений");
        Check(Inspect(data with { Movements = [] }).State == "review", "нет движения топлива");
        Check(Inspect(data with { Shift = shift with { End = null } }).State == "review", "открытая смена");
        Check(Inspect(data with { Shift = shift with { Deleted = 1 } }).State == "review", "удалённая смена");
        var bad = Snapshot.Build("demo", data with { DebtRows = [new(1, 1, 42, 100)] });
        Check(bad.StatementCharges.Single() is { PartnerId: null, Reason: "partner_conflict" }, "конфликт");
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            using (var state = new State(path))
            {
                state.SaveCatalog("demo", "first");
                var old = state.NextCatalog("demo")!;
                state.SaveCatalog("demo", "second");
                Check(!state.Ack(old) && state.NextCatalog("demo")!.Version > old.Version, "новая версия каталога");
                Check(state.Save(v) && !state.Save(v) && state.Pending("demo") == 1, "повторная загрузка");
                var d = state.Next("demo")!;
                Check(state.Save(bad) && !state.Ack(d) && state.Next("demo")!.Version == 2
                   && !state.Summary("demo").Contains("matched"), "исправление и запоздалый ответ API");
            }
            using var reopened = new State(path);
            Check(reopened.Pending("demo") == 1 && reopened.Next("demo")?.Version == 2, "перезапуск");
            Check(reopened.Save(v) && reopened.Next("demo")?.Version == 3, "возврат к прошлому состоянию");
            var mock = new FakeApi();
            using var http = new HttpClient(mock);
            var cfg = new Settings("demo", "", "", "", "https://azs.solo-gsm.ru", "test");
            var catMock = new FakeApi();
            using var catClient = new HttpClient(catMock);
            try { await DeliveryApi.Push(catClient, reopened, cfg, default, true); } catch (InvalidDataException) { }
            Check(reopened.NextCatalog("demo")?.Json == "second", "повтор каталога после перезапуска и ошибки подтверждения");
            await DeliveryApi.Push(catClient, reopened, cfg, default, true);
            Check(reopened.NextCatalog("demo")==null && reopened.Pending("demo")==1, "независимость очередей");
            await DeliveryApi.Push(http, reopened, cfg with { Url = "" }, default);
            Check(mock.Calls == 0 && !DeliveryApi.ValidUrl("http://azs.solo-gsm.ru"), "локальный режим");
            Check(!DeliveryApi.ValidUrl("https://example.invalid") && !DeliveryApi.ValidUrl("https://azs.solo-gsm.ru/path")
                && DeliveryApi.ValidUrl("https://azs.168-222-140-255.sslip.io"), "адрес кабинета");
            try { await DeliveryApi.Push(http, reopened, cfg, default); } catch (HttpRequestException) { }
            Check(reopened.Pending("demo") == 1, "нет сети");
            try { await DeliveryApi.Push(http, reopened, cfg, default); } catch (InvalidDataException) { }
            Check(reopened.Pending("demo") == 1, "неверный ответ");
            await DeliveryApi.Push(http, reopened, cfg, default);
            Check(reopened.Pending("demo") == 0 && !reopened.Save(v), "подтверждение и дедупликация");
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
