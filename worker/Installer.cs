using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.ServiceProcess;
using System.Security.Cryptography;
using System.Text.Json;
using FirebirdSql.Data.FirebirdClient;

namespace Station;

[SupportedOSPlatform("windows")]
static class Installer
{
    const string Name="TopazStationWorker";
    static string Exe=>Environment.ProcessPath!;
    static string Dest=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Name);
    internal static void CheckBundle()
    {
        Trade.Require(new FileInfo(Exe).Length>15_000_000&&Exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase),
            "Нужна полная сборка StationWorker-Setup.exe.");
    }
    static void Sc(params string[] args)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"sc.exe")){UseShellExecute=false};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        using var p=Process.Start(info)!;
        p.WaitForExit();
        Trade.Require(p.ExitCode==0,"Проверьте службу в Windows.");
    }
    static void Install(Action init,Action endpoint)
    {
        CheckBundle();
        if(ServiceController.GetServices().Any(x=>string.Equals(x.ServiceName,Name,StringComparison.OrdinalIgnoreCase))){
            ServiceSetup.Update();
            return;
        }
        Trade.Require(!Directory.Exists(Dest),"В папке программы есть файлы прежней установки. Проверьте службу.");
        if(!File.Exists(Settings.ConfigPath))init();
        else ReaderSetup.Verify(Settings.Load());
        if(Settings.Load().Url.Length==0)endpoint();
        Directory.CreateDirectory(Dest);
        var path=Path.Combine(Dest,"StationWorker.exe");
        File.Copy(Exe,path);
        try{
            Sc("create",Name,"binPath=","\""+path+"\" service","start=","auto","obj=","NT AUTHORITY\\LocalService");
        }catch{
            Directory.Move(Dest,Dest+".failed-"+Guid.NewGuid().ToString("N"));
            throw;
        }
        Sc("failure",Name,"reset=","86400","actions=","restart/60000/restart/120000/restart/300000");
        Sc("start",Name);
        Console.WriteLine("Служба установлена. Для настройки записи выберите пункт 2.");
    }
    internal static int Menu(Action init,Action endpoint)
    {
        if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
            Process.Start(new ProcessStartInfo(Exe){UseShellExecute=true,Verb="runas"});
            return 0;
        }
        using var mutex=new Mutex(true,@"Global\TopazStationWorker-Setup",out bool fresh);
        if(!fresh)return 1;
        while(true){
            Console.WriteLine("\nСОЛО · Воркер ТОПАЗа 0.5.0\n1  Установить или заменить прежнюю службу\n2  Проверить запись на копии и настроить обмен\n3  Состояние службы\n4  Подключить кабинет\n5  Отключить модуль записи\n0  Выход");
            try{
                switch(Program.Prompt("Выберите пункт","0")){
                    case "1":Install(init,endpoint);break;
                    case "2":Configure();break;
                    case "3":
                        Sc("query",Name);
                        var s=Settings.Load();
                        Console.WriteLine($"Станция {s.StationId}. Модуль записи "+(Writer.Load(s)==null?"отключён":"настроен"));
                        using(var q=new State(Settings.QueuePath))Console.Write(q.Summary(s.StationId));
                        break;
                    case "4":ServiceSetup.Connect(endpoint);break;
                    case "5":ServiceSetup.Connect(()=>{if(File.Exists(Writer.PathName))File.Move(Writer.PathName,Writer.PathName+".off-"+Guid.NewGuid().ToString("N"));});break;
                    case "0":return 0;
                }
            }catch(OperationCanceledException){Console.WriteLine("Отменено.");}
            catch(Exception e){Console.WriteLine(Program.Describe(e));}
        }
    }

    static void Configure()
    {
        var s=Settings.Load();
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
        var local=ReaderSetup.NewAccount(s.StationId,s.Database);
        var w=new Writer(s.StationId,s.Database,local.Login.Replace("AZS_RO_","AZS_RW_"),local.Password,s.Url);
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
        ServiceSetup.Connect(w.Save);
        Console.WriteLine("После появления сигнала модуля включите запись в настройках кабинета.");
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
