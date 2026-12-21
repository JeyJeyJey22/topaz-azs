using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Encodings.Web;

namespace Station;

record Shift(int Id, int Number, DateTime Start, DateTime? End, int Fault, int Deleted);
record Fuel(int Id, int Number, DateTime At, int FuelId, int TankId, int HoseId,
    int Mode, string ModeName, int Status, decimal Ordered, decimal Volume,
    decimal? Price, decimal Amount, decimal CashField, decimal NoncashField,
    decimal Discount, decimal Bonuses, int? AgentPartnerId);
record DebtRow(int Id, int OrderId, int PartnerId, decimal Amount);
record CashRow(int Id, int Kind, int DocId, int CashId, decimal Amount);
record Movement(int Id, int Kind, int DocId, int TankId, int FuelId, decimal Volume);
record Tank(int Id, int Number, string Fuel, decimal Start, decimal Received, decimal Pumped,
    decimal? Measured, decimal InDuct, decimal OutDuct, decimal Loss, decimal Surplus);
record Receipt(int Id, int TankId, int FuelId, int? PartnerId, decimal DocumentVolume,
    decimal Discrepancy, decimal? DocumentMass, decimal Price);
record ShopHead(int Id, DateTime At, int StorageId, int Mode, string ModeName, int Status,
    int ReturnFlag, decimal CashField, decimal NoncashField, decimal Discount, decimal Bonuses);
record ShopLine(int Id, int HeadId, int ItemId, int ItemUnitId, decimal Quantity,
    decimal Price, decimal Total, decimal Tax);
record Source(Shift Shift, Fuel[] Fuel, DebtRow[] DebtRows, CashRow[] Cash,
    Movement[] Movements, Tank[] Tanks, Receipt[] Receipts, ShopHead[] Shop, ShopLine[] Lines);
record Group(int Mode, string Name, int Count, decimal Volume, decimal Amount);
record Charge(int OrderId, int? PartnerId, decimal Amount, decimal? RegisterAmount,
    string State, string Reason);
record Snapshot(int Schema, string StationId, Source Data, Group[] FuelGroups,
    Charge[] StatementCharges, string[] Warnings)
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.Create(System.Text.Unicode.UnicodeRanges.BasicLatin,
            System.Text.Unicode.UnicodeRanges.Cyrillic)
    };

    // Codes observed at this station. Retain the original values even on an unexpected mapping.
    static readonly Dictionary<int, string> Known = new()
    { [101] = "Наличные", [103] = "Картой", [104] = "Без чека", [105] = "Ведомость" };

    public static Snapshot Build(string station, Source src)
    {
        var warnings = new SortedSet<string>(StringComparer.Ordinal);
        var sh = src.Shift;
        if (sh.Deleted != 0) warnings.Add("deleted");
        if (sh.Fault != 0) warnings.Add("shift_fault");
        if (sh.End == null) warnings.Add("open_shift");
        if (sh.End <= sh.Start) warnings.Add("invalid_end");
        if (src.Fuel.DistinctBy(x => x.Id).Count() != src.Fuel.Length ||
            src.Lines.DistinctBy(x => x.Id).Count() != src.Lines.Length)
            throw new InvalidDataException("Повторился ключ документа.");
        var charges = new List<Charge>();
        var debts = src.DebtRows.ToLookup(x => x.OrderId);
        var flows = src.Movements.Where(x => x.Kind == 6).ToLookup(x => x.DocId);
        var orders = src.Fuel.ToDictionary(x => x.Id);
        if (flows.Any(g => !orders.ContainsKey(g.Key))) warnings.Add("unmatched_fuel_movement");
        foreach (var f in src.Fuel)
        {
            bool known = Known.TryGetValue(f.Mode, out var name) && name == f.ModeName;
            if (!known) warnings.Add("unknown_payment_mapping");
            if (f.Status != 0) warnings.Add("unknown_fuel_status");
            // Do not infer received cash or debt from AmountCash.
            var entries = flows[f.Id].ToArray();
            bool linked = entries.Length == 1 && entries[0].Volume == -f.Volume &&
                          entries[0].TankId == f.TankId && entries[0].FuelId == f.FuelId;
            if (!linked) warnings.Add("check_fuel_link");
            if (f.Mode != 105)
            {
                if (debts.Contains(f.Id)) warnings.Add("debt_on_other_mode");
                continue;
            }
            var rows = debts[f.Id].ToArray();
            var partners = rows.Select(r => r.PartnerId).Distinct().ToArray();
            int? agent = f.AgentPartnerId is > 0 ? f.AgentPartnerId : null;
            bool conflict = partners.Length > 1 || (partners.Length == 1 &&
                (partners[0] <= 0 || (agent != null && partners[0] != agent)));
            int? partner = conflict ? null : partners.Length == 1 ? partners[0] : agent;
            decimal? sum = rows.Length > 0 ? rows.Sum(x => x.Amount) : null;
            string reason =
                !known ? "mode_mismatch" :
                conflict ? "partner_conflict" :
                partner == null ? "missing_partner" :
                sh.Deleted != 0 || sh.Fault != 0 || sh.End == null || sh.End <= sh.Start ? "shift_not_final" :
                f.Status != 0 || f.Amount <= 0 || f.Volume <= 0 ? "check_order" :
                !linked ? "check_fuel_link" :
                rows.Length == 0 ? "agent_only" :
                rows.Length != 1 || sum != f.Amount ? "check_debt_register" : "matched";
            if (reason != "matched") warnings.Add(reason);
            charges.Add(new(f.Id, partner, f.Amount, sum, reason == "matched" ? "matched" : "review", reason));
        }
        foreach (var t in src.Tanks)
            if (t.Pumped != src.Fuel.Where(f => f.TankId == t.Id).Sum(f => f.Volume))
                warnings.Add("tank_mismatch");
        if (src.Fuel.Any(f => !src.Tanks.Any(t => t.Id == f.TankId))) warnings.Add("missing_tank");
        if (src.Shop.Length > 0) warnings.Add("check_shop_status");
        var groups = src.Fuel.GroupBy(f => (f.Mode, f.ModeName)).OrderBy(g => g.Key.Mode)
            .ThenBy(g => g.Key.ModeName, StringComparer.Ordinal)
            .Select(g => new Group(g.Key.Mode, g.Key.ModeName, g.Count(), g.Sum(x => x.Volume), g.Sum(x => x.Amount))).ToArray();
        return new(1, station, src, groups, charges.ToArray(), warnings.ToArray());
    }

    public string Report()
    {
        var s = Data.Shift;
        var b = new StringBuilder();
        b.AppendLine($"Станция {StationId} • смена № {s.Number} (ID {s.Id})");
        b.AppendLine($"{s.Start:dd.MM.yyyy HH:mm:ss} — {(s.End?.ToString("dd.MM.yyyy HH:mm:ss") ?? "открыта")}");
        b.AppendLine("Топливо. Суммы заказов по способу оплаты");
        foreach (var g in FuelGroups)
            b.AppendLine($"{g.Mode} {g.Name} | {g.Count} зак. | {g.Volume:F2} л | {g.Amount:F2} руб.");
        b.AppendLine($"Всего {Data.Fuel.Length} зак. | {Data.Fuel.Sum(f => f.Volume):F2} л | {Data.Fuel.Sum(f => f.Amount):F2} руб.");
        b.AppendLine($"Кассовый регистр по типу 6: {Data.Cash.Where(x => x.Kind == 6).Sum(x => x.Amount):F2} руб.");
        var cashRows = Data.Cash.Where(x => x.Kind == 6).ToLookup(x => x.DocId);
        foreach (var g in Data.Fuel.GroupBy(f => f.Mode).OrderBy(g => g.Key))
        {
            var linked = g.Where(f => cashRows.Contains(f.Id)).ToList();
            var register = linked.Sum(f => cashRows[f.Id].Sum(c => c.Amount));
            var matched = linked.Count(f => cashRows[f.Id].Sum(c => c.Amount) == f.Amount);
            b.AppendLine($"Код {g.Key} | по DocID найдено {linked.Count} из {g.Count()} | совпала сумма у {matched} | регистр {register:F2} руб.");
        }
        foreach (var t in Data.Tanks)
            b.AppendLine($"Резервуар {t.Number} {t.Fuel} | отпуск {t.Pumped:F2} л | замер {t.Measured?.ToString("F2") ?? "нет"}");
        b.AppendLine($"Магазин: документов {Data.Shop.Length}, строк {Data.Lines.Length}, сумма строк до проверки статуса и возвратов {Data.Lines.Sum(x => x.Total):F2} руб.");
        foreach (var g in Data.Shop.GroupBy(h => (h.Status, h.ReturnFlag, h.Mode)))
            b.AppendLine($"Магазин | статус {g.Key.Status} | возврат {g.Key.ReturnFlag} | код оплаты {g.Key.Mode} | документов {g.Count()}");
        b.AppendLine("Ведомости. Начисления смены до учёта погашений");
        b.AppendLine($"Записей регистра долгов по типу 6 и ID заказов по ведомости: {Data.DebtRows.Length}");
        foreach (var g in StatementCharges.GroupBy(c => (c.PartnerId, c.Reason)).OrderBy(g => g.Key.PartnerId))
            b.AppendLine($"ID контрагента {g.Key.PartnerId?.ToString() ?? "не определён"} | {g.Count()} зак. | {g.Sum(c => c.Amount):F2} руб. | {g.Key.Reason}");
        b.AppendLine($"Сверено {StatementCharges.Where(c => c.State == "matched").Sum(x => x.Amount):F2} руб. | проверить {StatementCharges.Where(c => c.State == "review").Sum(x => x.Amount):F2} руб.");
        b.AppendLine($"Проверки: {(Warnings.Length > 0 ? string.Join(", ", Warnings) : "расхождений в выполненных проверках нет")}");
        return b.ToString();
    }
}
