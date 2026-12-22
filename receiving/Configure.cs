using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;
using FirebirdSql.Data.FirebirdClient;

namespace Station;

[SupportedOSPlatform("windows")]
static class ReceivingSetup
{
    internal static void Configure(Settings s)
    {
        Trade.Require(DeliveryApi.ValidUrl(s.Url)&&s.Token.Length>0,"Сначала подключите кабинет.");
        Trade.Require(Writer.Load(s)==null,"Запись уже настроена. Проверьте раздел настроек в кабинете.");
        Console.WriteLine("Рабочая база "+s.Database+". Будет сделана резервная копия и проверка на восстановленной копии. Выберите время низкой нагрузки.");
        if(Program.Prompt("Для создания копии и проверки введите TEST")!="TEST")return;
        var admin=s with {Login="SYSDBA",Password=Program.Secret("Пароль SYSDBA для проверки на этом ПК")};
        var copy=Backup(admin);
        using(var db=TopazDb.Connect(admin with {Database=copy})){
            using var tx=Writer.Begin(db);
            Probe(new Trade(db,tx));
            tx.Rollback();
        }
        Console.WriteLine("На копии проверены создание товара, его цена, строка прихода, движение остатка и повтор задания.");
        Console.WriteLine("На рабочей базе "+s.Database+" будет создан отдельный пользователь для справочников и приходов. Пароль администратора не сохраняется.");
        if(Program.Prompt("После резервного копирования для настройки записи введите WRITE")!="WRITE")return;
        var w=new Writer(s.StationId,s.Database,"AZS_RW_"+Convert.ToHexString(RandomNumberGenerator.GetBytes(6)),
            RandomNumberGenerator.GetString("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_-",8),s.Url);
        using(var db=TopazDb.Connect(admin)){
            using var tx=Writer.Begin(db);
            void Exec(string sql){using var cmd=new FbCommand(sql,db,tx);cmd.ExecuteNonQuery();}
            Exec($"CREATE USER {w.Login} PASSWORD '{w.Password}'");
            foreach(var table in new[]{"dcItems","dcItemUnits","dcItemCodes","dcItemPrices","trInBillH","trInBillD"})
                Exec($"GRANT SELECT, INSERT ON \"{table}\" TO USER {w.Login}");
            foreach(var table in new[]{"dcUnits","dcPartners","dcStorages","dcPrices","dcNds","dcNp","rgItemRests"})
                Exec($"GRANT SELECT ON \"{table}\" TO USER {w.Login}");
            Exec($"GRANT UPDATE (\"Value\") ON \"dcItemPrices\" TO USER {w.Login}");
            Exec($"GRANT EXECUTE ON PROCEDURE \"trDoInBill\" TO USER {w.Login}");
            tx.Commit();
        }
        Console.WriteLine("Создан "+w.Login);
        using(var db=w.Connect()){
            using var tx=TopazDb.ReadOnly(db);
            using var cmd=new FbCommand("SELECT CURRENT_USER FROM RDB$DATABASE",db,tx);
            Trade.Require(cmd.ExecuteScalar()?.ToString()?.Trim()==w.Login,"Проверьте служебного пользователя.");
        }
        w.Save();
        Console.WriteLine("Доступ настроен.");
    }
    static string Backup(Settings admin)
    {
        var tool=new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles}
            .Select(root=>Path.Combine(Environment.GetFolderPath(root),"Firebird","Firebird_2_5","bin","gbak.exe"))
            .FirstOrDefault(File.Exists)??throw new InvalidDataException("Не найден gbak.exe из Firebird 2.5 в Program Files.");
        var folder=Path.Combine(Settings.Home,"check-"+Guid.NewGuid().ToString("N"));
        var free=new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace;
        Trade.Require(free>new FileInfo(admin.Database).Length*3+2_000_000_000L,"Недостаточно места для двух копий базы и резерва.");
        Directory.CreateDirectory(folder);
        var backup=Path.Combine(folder,"Topaz.fbk");
        var copy=Path.Combine(folder,"Test.fdb");
        Console.WriteLine("Резервная копия "+backup);
        void Gbak(params string[] args){
            var info=new ProcessStartInfo(tool){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(tool)!};
            foreach(var arg in args)info.ArgumentList.Add(arg);
            info.Environment["ISC_USER"]=admin.Login;
            info.Environment["ISC_PASSWORD"]=admin.Password;
            using var proc=Process.Start(info)!;
            proc.WaitForExit();
            Trade.Require(proc.ExitCode==0,"Ошибка gbak. Запись отключена.");
        }
        Gbak("-b","-g","127.0.0.1:"+admin.Database,backup);
        Trade.Require(new FileInfo(backup).Length>0,"Нет файла копии.");
        Console.WriteLine("Проверяю восстановление в "+copy);
        Gbak("-c",backup,"127.0.0.1:"+copy);
        Trade.Require(new FileInfo(copy).Length>0,"Проверьте восстановление.");
        return copy;
    }

    static void Probe(Trade trade)
    {
        var row=trade.Row("""
            SELECT FIRST 1 i."ItemID",i."Name",i."NdsID",p."PriceID",s."StorageID",c."PartnerID"
            FROM "dcItems" i JOIN "dcItemPrices" v ON v."ItemID"=i."ItemID"
            JOIN "dcPrices" p ON p."PriceID"=v."PriceID"
            CROSS JOIN "dcStorages" s CROSS JOIN "dcPartners" c
            WHERE i."IsService"=0 AND i."IsMonitoringItem"=0 AND i."IsSet"=0 AND i."ItemID">0
            AND p."PriceID">0 AND s."StorageID">0 AND c."PartnerID">0
            """)??throw new InvalidDataException("Для проверки нужны обычный товар с ценой, поставщик, склад и вид цены.");
        string ext="S"+Convert.ToHexString(RandomNumberGenerator.GetBytes(7));
        var product=JsonSerializer.SerializeToElement(new {ext,name="Тест на копии",barcode=ext,template=row[0],templateName=row[1].ToString()!.Trim(),ndsId=row[2],priceType=row[3],price=1100});
        var doc=JsonSerializer.SerializeToElement(new {
            topaz=RandomNumberGenerator.GetInt32(1000000000,1900000000).ToString(),date=DateTime.Today.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture),
            priceType="@id:"+row[3],storage="@id:"+row[4],partner="@id:"+row[5],within=true,sum="10.00",
            lines=new[]{new {item=ext,qty="1",price="10",amount="10",total="10",unit="@base",nds="@base",factor="1"}}
        });
        foreach(var pair in new[]{("product",product),("bill",doc)}){
            var key=Guid.NewGuid();
            Trade.Require(trade.Apply(pair.Item1,pair.Item2,key)==trade.Apply(pair.Item1,pair.Item2,key),"Ошибка повтора.");
        }
    }
}
