using System.Data.Common;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace Station;

sealed record Catalog(DateTimeOffset StartedAt, Dictionary<string,List<Dictionary<string,object?>>> Tables)
{
    public string Format => "topaz-catalog-v1";
    public string StockStatus => "unverified";

    // Keep multi-valued codes, price lists and packs separate. Never join them to stock.
    static readonly Dictionary<string,string> Fields = new()
    {
        ["dcItems"] = "ItemID ItemsGrpID Name FullName UnitID NdsID NpID IsService ItemCode ExtCode IsSet IsMonitoringItem",
        ["dcItemsGrps"] = "ItemsGrpID ParentID Name ExtCode PriceID",
        ["dcItemCodes"] = "ItemCodeID ItemID ItemCode",
        ["dcItemSets"] = "ItemSetID OwnerID ItemID Quantity",
        ["dcUnits"] = "UnitID Name FullName ExtCode",
        ["dcItemUnits"] = "ItemUnitID ItemID UnitID Factor",
        ["dcNds"] = "NdsID Name Tax",
        ["dcNp"] = "NpID Name Tax",
        ["dcPrices"] = "PriceID BasePriceID Name ExtCode WithinNDS",
        ["dcItemPrices"] = "ItemPriceID ItemID PriceID Value",
        ["dcStorages"] = "StorageID FirmID Name FullName ExtCode",
        ["dcPartners"] = "PartnerID Name ExtCode",
        ["dcFuelUnits"] = "FuelUnitID Name FullName ExtCode Deleted",
        ["dcFuels"] = "FuelID Name FullName Price ExtCode FuelUnitID NdsID Deleted",
        ["dcTanks"] = "TankID Num Name ExtCode FuelID MaxVolume Deleted"
    };

    // Only the shop tables below travel to the station API. The broader local
    // diagnostic export can also contain partner names and fuel infrastructure.
    static readonly Dictionary<string,string> ShopFields = new()
    {
        ["dcItems"] = "ItemID Name FullName ItemsGrpID UnitID ItemCode ExtCode IsService NdsID IsSet IsMonitoringItem",
        ["dcItemsGrps"] = "ItemsGrpID Name ParentID",
        ["dcUnits"] = "UnitID Name",
        ["dcItemCodes"] = "ItemCodeID ItemID ItemCode",
        ["dcPrices"] = "PriceID Name",
        ["dcItemPrices"] = "ItemPriceID ItemID PriceID Value",
        ["dcPaymentModes"] = "PaymentModeID Name",
        ["dcStorages"] = "StorageID Name"
    };

    internal static string ShopJson(DbConnection db, DbTransaction tx, DateTimeOffset started, string station)
    {
        var catalog = Read(db, tx, started, true);
        return JsonSerializer.Serialize(new { schema = 1, stationId = station, captured = started,
            tables = catalog.Tables }, new JsonSerializerOptions {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
            });
    }

    internal static Catalog Read(DbConnection db, DbTransaction tx, DateTimeOffset started, bool shopOnly = false)
    {
        var result = new Catalog(started, new());
        void Fetch(string table, string sql)
        {
            using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            var rows = result.Tables[table] = new();
            try
            {
                using var rd = cmd.ExecuteReader();
                var names = Enumerable.Range(0,rd.FieldCount).Select(rd.GetName).ToArray();
                while (rd.Read())
                {
                    var row = new Dictionary<string,object?>();
                    for (int i = 0; i < names.Length; i++)
                        row.Add(names[i], rd.IsDBNull(i) ? null : rd.GetValue(i));
                    rows.Add(row);
                }
            }
            catch (DbException)
            {
                Console.Error.WriteLine($"Ошибка чтения таблицы {table}.");
                throw;
            }
        }
        foreach (var (table, list) in (shopOnly ? ShopFields : Fields))
        {
            var fields = list.Split(' ').Select(name => $"\"{name}\"");
            Fetch(table, $"SELECT {string.Join(", ", fields)} FROM \"{table}\" ORDER BY 1");
        }
        foreach (var table in new[] { "rgItemRests", "rgItemRestsChange" })
            Fetch(table, $"""
                SELECT "StorageID", "ItemID", SUM("Quantity") AS "QuantitySum", COUNT(*) AS "RowCount",
                       MAX("Date") AS "LastDate"
                FROM "{table}" GROUP BY "StorageID", "ItemID" ORDER BY 1, 2
                """);
        return result;
    }

    internal string Summary()
    {
        var text = new StringBuilder();
        text.AppendLine($"ТОПАЗ · начало выгрузки {StartedAt:dd.MM.yyyy HH:mm:ss zzz}");
        var items = Tables["dcItems"];
        var codes = items.Concat(Tables["dcItemCodes"])
            .Select(r => (Id:r["ItemID"], Code:r["ItemCode"]?.ToString()?.Trim()))
            .Where(x => !string.IsNullOrEmpty(x.Code)).Distinct().ToArray();
        var coded = codes.Select(x => x.Id).ToHashSet();
        var priced = Tables["dcItemPrices"].Where(r => r["Value"] != null).Select(r => r["ItemID"]).ToHashSet();
        text.AppendLine($"Карточек товаров и услуг — {items.Count}");
        text.AppendLine($"Разных кодов — {codes.Select(x => x.Code).Distinct().Count()}");
        text.AppendLine($"Кодов у нескольких карточек — {codes.GroupBy(x => x.Code).Count(g => g.Count() > 1)}");
        text.AppendLine($"Карточек без кода — {items.Count(r => !coded.Contains(r["ItemID"]))}");
        text.AppendLine($"Карточек без явной цены — {items.Count(r => !priced.Contains(r["ItemID"]))}");
        text.AppendLine($"Контрагентов — {Tables["dcPartners"].Count}");
        text.AppendLine($"Видов топлива — {Tables["dcFuels"].Count}, резервуаров — {Tables["dcTanks"].Count} (включая архив)");
        text.AppendLine("Виды цен и число строк с ценами");
        foreach (var p in Tables["dcPrices"])
            text.AppendLine($"  №{p["PriceID"]} {p["Name"]} — {Tables["dcItemPrices"].Count(r => Equals(r["PriceID"],p["PriceID"]))}");
        text.AppendLine("Склады");
        foreach (var s in Tables["dcStorages"]) text.AppendLine($"  №{s["StorageID"]} {s["Name"]}");
        text.AppendLine("Число пар склад / товар по каждому регистру");
        foreach (var t in new[]{"rgItemRests","rgItemRestsChange"}) text.AppendLine($"  {t} — {Tables[t].Count}");
        text.AppendLine("Суммы регистров требуют сверки с отчётом ТОПАЗа. Не складывайте их.");
        return text.ToString();
    }

    internal void Save()
    {
        var folder = Path.GetFullPath($"catalog-{StartedAt:yyyyMMdd-HHmmss-fff}");
        var temp = folder + ".partial";
        if (Directory.Exists(folder) || Directory.Exists(temp))
            throw new InvalidDataException("Папка уже существует. Повторите выгрузку.");
        var summary = Summary();
        Directory.CreateDirectory(temp);
        using (var file = File.Open(Path.Combine(temp, "catalog.json"), FileMode.CreateNew, FileAccess.Write))
            JsonSerializer.Serialize(file, this, new JsonSerializerOptions {
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic),
                WriteIndented = true
            });
        File.WriteAllText(Path.Combine(temp, "summary.txt"), summary, new UTF8Encoding(true));
        Directory.Move(temp, folder);
        Console.WriteLine(summary);
        Console.WriteLine("Готово. Папка " + folder);
        Console.WriteLine("В catalog.json есть названия контрагентов и цены. Для проверки достаточно summary.txt.");
    }
}
