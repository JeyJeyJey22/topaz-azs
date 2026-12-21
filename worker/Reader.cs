using FirebirdSql.Data.FirebirdClient;
using System.Data.Common;

namespace Station;

static class TopazDb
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

    internal static int[] Recent(FbConnection db, int? cursor)
    {
        using var tx = ReadOnly(db);
        var ids = new SortedSet<int>();
        // Revisit recent shifts even when their IDs have already been observed.
        void Collect(string sql, int? after = null)
        {
            using var cmd = new FbCommand(sql, db, tx);
            if (after.HasValue) cmd.Parameters.Add("@after", FbDbType.Integer).Value = after.Value;
            using var rd = cmd.ExecuteReader();
            while (rd.Read()) ids.Add(rd.GetInt32(0));
        }
        Collect("""SELECT FIRST 3 "SessionID" FROM "sysSessions" ORDER BY "SessionID" DESC""");
        if (cursor.HasValue)
        {
            var next = ids.ToArray();
            ids.Clear();
            Collect("""SELECT FIRST 10 "SessionID" FROM "sysSessions" WHERE "SessionID">@after ORDER BY "SessionID" """, cursor);
            if (ids.Count < 10) ids.UnionWith(next);
        }
        tx.Rollback();
        return ids.ToArray();
    }
    public static Snapshot Read(FbConnection db, string station, int id)
    {
        using var tx = ReadOnly(db);
        var source = new StationReader(db, tx).Read(id);
        tx.Rollback();
        return Snapshot.Build(station, source);
    }
}

sealed class StationReader(DbConnection db, DbTransaction tx)
{
    static int I(DbDataReader r, int i) => r.GetInt32(i);
    static int? Optional(DbDataReader r, int i) => r.IsDBNull(i) ? null : I(r, i);
    static decimal N(DbDataReader r, int i) => r.GetDecimal(i);
    static string Text(DbDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i).Trim();
    static DateTime At(DbDataReader r, int i) => DateTime.SpecifyKind(r.GetDateTime(i), DateTimeKind.Unspecified);
    T[] List<T>(int id, string sql, Func<DbDataReader, T> parse)
    {
        using var cmd = db.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.CommandTimeout = 20;
        var p = cmd.CreateParameter();
        p.ParameterName = "@id"; p.DbType = System.Data.DbType.Int32; p.Value = id; cmd.Parameters.Add(p);
        using var rows = cmd.ExecuteReader();
        var result = new List<T>();
        while (rows.Read()) result.Add(parse(rows));
        return result.ToArray();
    }
    internal Source Read(int id)
    {
        var shift = List(id, """
            SELECT s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."RegFault", s."Deleted"
            FROM "sysSessions" s WHERE s."SessionID"=@id
            """, r => new Shift(I(r, 0), I(r, 1), At(r, 2), r.IsDBNull(3) ? null : At(r, 3), I(r, 4), I(r, 5))).SingleOrDefault()
            ?? throw new InvalidDataException("Смена с указанным SessionID не найдена.");
        var fuel = List(id, """
            SELECT o."OrderID", o."OrderNum", o."DateTime", o."FuelID", o."TankID", o."HoseID",
                   o."PaymentModeID", m."Name", o."StatusOrder", o."VolumeOrdered", o."Volume",
                   o."Price", o."Amount", o."AmountCash", o."AmountCashless", o."AmountDiscount",
                   o."AmountBonuses", a."PartnerID"
            FROM "flOrders" o LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID"=o."PaymentModeID"
            LEFT JOIN "dcAgents" a ON a."AgentID"=o."AgentID" AND o."PaymentModeID"=105
            WHERE o."SessionID"=@id ORDER BY o."OrderID"
            """, r => new Fuel(I(r, 0), I(r, 1), At(r, 2), I(r, 3), I(r, 4), I(r, 5), I(r, 6), Text(r, 7),
                I(r, 8), N(r, 9), N(r, 10), r.IsDBNull(11) ? null : N(r, 11), N(r, 12), N(r, 13), N(r, 14), N(r, 15), N(r, 16), Optional(r, 17)));
        // rgDebts has no SessionID. Type 6 is the fuel issue observed on this installation.
        var debts = fuel.Any(f => f.Mode == 105) ? List(id, """
            SELECT d."RgDebtID",d."DocID",d."PartnerID",d."Amount"
            FROM "rgDebts" d JOIN "flOrders" o ON o."OrderID"=d."DocID"
            WHERE d."DocTypeID"=6 AND o."SessionID"=@id AND o."PaymentModeID"=105 ORDER BY d."RgDebtID"
            """, r => new DebtRow(I(r, 0), I(r, 1), I(r, 2), N(r, 3))) : Array.Empty<DebtRow>();
        var cash = List(id, """
            SELECT c."RgCashID",c."DocTypeID",c."DocID",c."CashID",c."Amount"
            FROM "rgCashes" c WHERE c."SessionID"=@id ORDER BY c."RgCashID"
            """, r => new CashRow(I(r, 0), I(r, 1), I(r, 2), I(r, 3), N(r, 4)));
        var moves = List(id, """
            SELECT f."FuelRegID",f."DocTypeID",f."DocID",f."TankID",f."FuelID",f."Volume"
            FROM "rgFuels" f WHERE f."SessionID"=@id ORDER BY f."FuelRegID"
            """, r => new Movement(I(r, 0), I(r, 1), I(r, 2), I(r, 3), I(r, 4), N(r, 5)));
        var tanks = List(id, """
            SELECT t."TankID",t."TankNum",t."FuelName",t."StartFuelVolume",t."ReceptVolume",
                   t."PumpVolume",t."FactFuelVolume",t."InDuctVolume",t."OutDuctVolume",t."LossVolume",t."SurplusVolume"
            FROM "flSesTanks" t WHERE t."SessionID"=@id ORDER BY t."TankID"
            """, r => new Tank(I(r, 0), r.GetInt16(1), Text(r, 2), N(r, 3), N(r, 4), N(r, 5), r.IsDBNull(6) ? null : N(r, 6),
                N(r, 7), N(r, 8), N(r, 9), N(r, 10)));
        var receipts = List(id, """
            SELECT a."ReceptID",a."TankID",a."FuelID",a."PartnerID",a."DocVolume",a."Discrepancy",a."DocMass",a."DocFuelPrice"
            FROM "flRecepts" a WHERE a."SessionID"=@id ORDER BY a."ReceptID"
            """, r => new Receipt(I(r, 0), I(r, 1), I(r, 2), Optional(r, 3), N(r, 4), N(r, 5), r.IsDBNull(6) ? null : N(r, 6), N(r, 7)));
        var heads = List(id, """
            SELECT h."FastTradeHID",h."DateDoc",h."StorageID",h."PaymentModeID",m."Name",h."Status",
                   h."IsReturn",h."AmountCash",h."AmountCashless",h."AmountDiscount",h."AmountBonuses"
            FROM "trFastTradeH" h LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID"=h."PaymentModeID"
            WHERE h."SessionID"=@id ORDER BY h."FastTradeHID"
            """, r => new ShopHead(I(r, 0), At(r, 1), I(r, 2), I(r, 3), Text(r, 4), I(r, 5), I(r, 6), N(r, 7), N(r, 8), N(r, 9), N(r, 10)));
        var lines = List(id, """
            SELECT d."FastTradeDID",d."FastTradeHID",d."ItemID",d."ItemUnitID",d."Quantity",
                   d."Price",d."Total",d."NdsAmount"
            FROM "trFastTradeD" d JOIN "trFastTradeH" h ON h."FastTradeHID"=d."FastTradeHID"
            WHERE h."SessionID"=@id ORDER BY d."FastTradeDID"
            """, r => new ShopLine(I(r, 0), I(r, 1), I(r, 2), I(r, 3), N(r, 4), N(r, 5), N(r, 6), N(r, 7)));
        return new(shift, fuel, debts, cash, moves, tanks, receipts, heads, lines);
    }
}
