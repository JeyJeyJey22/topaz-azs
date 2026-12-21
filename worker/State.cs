using Microsoft.Data.Sqlite;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Station;

record Delivery(string Station, int Shift, long Version, string Json)
{
    internal bool IsCatalog => Shift == 0;
    internal string Resource => IsCatalog ? "catalog" : $"shifts/{Shift}";
    internal string Key => IsCatalog ? $"{Station}-catalog-{Version}" : $"{Station}-{Shift}-{Version}";
}

// Full snapshots replace older revisions. Only the newest pending revision of each
// shift is needed, including after a long offline period.
sealed class State : IDisposable
{
    readonly SqliteConnection db;
    public State(string path)
    {
        db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ConnectionString);
        db.Open();
        using var c = Cmd("""
            PRAGMA journal_mode=WAL;
            PRAGMA synchronous=FULL;
            CREATE TABLE IF NOT EXISTS shifts(
              station TEXT NOT NULL, sid INTEGER NOT NULL, version INTEGER NOT NULL,
              payload TEXT NOT NULL, pending INTEGER NOT NULL, active INTEGER NOT NULL,
              updated INTEGER NOT NULL, PRIMARY KEY(station,sid));
            CREATE TABLE IF NOT EXISTS catalogs(
              station TEXT PRIMARY KEY, version INTEGER NOT NULL, payload TEXT NOT NULL,
              pending INTEGER NOT NULL, updated INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS charges(
              station TEXT NOT NULL, sid INTEGER NOT NULL, oid INTEGER NOT NULL, partner INTEGER,
              kopecks INTEGER NOT NULL, state TEXT NOT NULL, reason TEXT NOT NULL,
              PRIMARY KEY(station,sid,oid));
            """);
        c.ExecuteNonQuery();
    }
    SqliteCommand Cmd(string sql, params object?[] values)
    {
        var c = db.CreateCommand(); c.CommandText = sql;
        for (int i = 0; i < values.Length; i++) c.Parameters.AddWithValue("$p" + i, values[i] ?? DBNull.Value);
        return c;
    }
    public bool Save(Snapshot value)
    {
        var sid = value.Data.Shift.Id;
        var station = value.StationId;
        string json = JsonSerializer.Serialize(value, Snapshot.Json);
        using var tx = db.BeginTransaction();
        using var save = Cmd("""
            INSERT INTO shifts(station,sid,version,payload,pending,active,updated)
            VALUES($p0,$p1,1,$p2,1,$p3,$p4)
            ON CONFLICT(station,sid) DO UPDATE SET version=version+1,payload=excluded.payload,
              pending=1,active=excluded.active,updated=excluded.updated
            WHERE shifts.payload <> excluded.payload
            """, station, sid, json, value.Data.Shift.End == null && value.Data.Shift.Deleted == 0 ? 1 : 0,
              DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        save.Transaction = tx;
        if (save.ExecuteNonQuery() == 0) { tx.Rollback(); return false; }
        using var clear = Cmd("DELETE FROM charges WHERE station=$p0 AND sid=$p1", station, sid);
        clear.Transaction = tx; clear.ExecuteNonQuery();
        foreach (var x in value.StatementCharges)
        {
            using var c = Cmd("INSERT INTO charges VALUES($p0,$p1,$p2,$p3,$p4,$p5,$p6)",
                station, sid, x.OrderId, x.PartnerId, decimal.ToInt64(x.Amount * 100m), x.State, x.Reason);
            c.Transaction = tx; c.ExecuteNonQuery();
        }
        tx.Commit(); return true;
    }
    public int? Cursor(string station)
    {
        using var c = Cmd("SELECT max(sid) FROM shifts WHERE station=$p0", station);
        return c.ExecuteScalar() is long v ? checked((int)v) : null;
    }
    public List<int> Active(string station)
    {
        using var c = Cmd("SELECT sid FROM shifts WHERE station=$p0 AND active=1", station);
        using var r = c.ExecuteReader();
        var result = new List<int>(); while (r.Read()) result.Add(r.GetInt32(0)); return result;
    }
    public int Pending(string station)
    {
        using var c = Cmd("SELECT count(*) FROM shifts WHERE station=$p0 AND pending=1", station);
        return Convert.ToInt32(c.ExecuteScalar());
    }
    public Delivery? Next(string station)
    {
        using var c = Cmd("SELECT sid,version,payload FROM shifts WHERE station=$p0 AND pending=1 ORDER BY updated,sid LIMIT 1", station);
        using var r = c.ExecuteReader();
        return r.Read() ? new(station, r.GetInt32(0), r.GetInt64(1), r.GetString(2)) : null;
    }
    public void SaveCatalog(string station, string json)
    {
        using var c = Cmd("""
            INSERT INTO catalogs(station,version,payload,pending,updated) VALUES($p0,$p2,$p1,1,$p2)
            ON CONFLICT(station) DO UPDATE SET version=max(catalogs.version+1,excluded.version),
            payload=excluded.payload,pending=1,updated=excluded.updated
            """, station, json, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        c.ExecuteNonQuery();
    }
    public Delivery? NextCatalog(string station)
    {
        using var cmd = Cmd("SELECT version,payload FROM catalogs WHERE station=$p0 AND pending=1",station);
        using var r = cmd.ExecuteReader();
        return r.Read() ? new(station,0,r.GetInt64(0),r.GetString(1)) : null;
    }
    public bool Ack(Delivery d)
    {
        if (d.IsCatalog)
        {
            using var ack = Cmd("UPDATE catalogs SET pending=0 WHERE station=$p0 AND version=$p1 AND pending=1", d.Station, d.Version);
            return ack.ExecuteNonQuery() == 1;
        }
        using var c = Cmd("UPDATE shifts SET pending=0 WHERE station=$p0 AND sid=$p1 AND version=$p2 AND pending=1", d.Station, d.Shift, d.Version);
        return c.ExecuteNonQuery() == 1;
    }
    public string Summary(string station)
    {
        var b = new StringBuilder($"Станция {station}. Последний ID смены {Cursor(station)}. В очереди {Pending(station)}.\n");
        using (var cat = Cmd("SELECT updated,pending FROM catalogs WHERE station=$p0",station))
        using (var row = cat.ExecuteReader())
            b.AppendLine(row.Read() ? $"Каталог от {DateTimeOffset.FromUnixTimeMilliseconds(row.GetInt64(0)).LocalDateTime:G} — {(row.GetInt32(1)==1 ? "в очереди" : "принят сервером")}" : "Каталог ещё не прочитан.");
        b.AppendLine("Ведомости только за загруженные смены, до зачёта оплат.");
        using var c = Cmd("""
            SELECT partner,reason,count(*),sum(kopecks) FROM charges
            WHERE station=$p0 GROUP BY partner,reason ORDER BY partner,reason
            """, station);
        using var r = c.ExecuteReader();
        while (r.Read()) b.AppendLine($"Контрагент {(r.IsDBNull(0) ? "?" : r.GetInt32(0))} | {r.GetString(1)} | {r.GetInt32(2)} зак. | {r.GetInt64(3) / 100m:F2} руб.");
        return b.ToString();
    }
    public void Dispose() => db.Dispose();
}

static class DeliveryApi
{
    internal static bool ValidUrl(string url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo == "" && uri.Query == "" && uri.Fragment == "";
    internal static async Task Push(HttpClient client, State queue, Settings settings, CancellationToken cancel, bool catalog = false)
    {
        if (string.IsNullOrEmpty(settings.Url)) return;
        if (!ValidUrl(settings.Url) || string.IsNullOrWhiteSpace(settings.Token))
            throw new InvalidDataException("Проверьте HTTPS-адрес и токен.");
        for (int n = 0; n < (catalog ? 1 : 10); n++)
        {
            var d = catalog ? queue.NextCatalog(settings.StationId) : queue.Next(settings.StationId);
            if (d == null) break;
            using var request = new HttpRequestMessage(HttpMethod.Put,
                $"{settings.Url.TrimEnd('/')}/v1/stations/{d.Station}/{d.Resource}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Token);
            request.Headers.Add("Idempotency-Key", d.Key);
            request.Headers.Add(catalog ? "X-Catalog-Revision" : "X-Shift-Revision", d.Version.ToString(System.Globalization.CultureInfo.InvariantCulture));
            request.Content = new StringContent(d.Json, Encoding.UTF8, "application/json");
            using var response = await client.SendAsync(request, cancel);
            response.EnsureSuccessStatusCode();
            if (!response.Headers.TryGetValues("X-Ack-Key", out var a) || a.SingleOrDefault() != d.Key)
                throw new InvalidDataException("Нет точного подтверждения API. Пакет остаётся в очереди.");
            queue.Ack(d);
        }
    }
}
