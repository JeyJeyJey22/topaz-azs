using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;

namespace Station;

static partial class Program
{
    internal const string Cabinet="https://azs.solo-gsm.ru/?receive=1#shop";
    internal const string Name="SoloReceiving";
    const string Reader="TopazStationWorker";
    static string Exe=>Environment.ProcessPath!;
    static string Folder(string name)=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),name);
    static string Target=>Path.Combine(Folder(Name),Name+".exe");
    [SupportedOSPlatform("windows")]
    static string? Image(string name)=>Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\"+name,"ImagePath",null)?.ToString()?.Replace("\"","").Trim();

    internal static async Task<int> Main(string[] args)
    {
        if(args.FirstOrDefault()=="self-test"){
            await TradeChecks.Run();
            return 0;
        }
        if(!OperatingSystem.IsWindows())return 1;
        if(args.FirstOrDefault()=="service"){ ServiceBase.Run(new ReceivingService());return 0; }
        Console.OutputEncoding=Encoding.UTF8;
        try{
            if(args.FirstOrDefault()=="setup")return Setup();
            // The receiving desk needs neither station credentials nor administrator privileges.
            if(Image(Reader)==null || args.FirstOrDefault()=="open")return Open();
            Console.WriteLine("Соло · Приёмка 0.7.0\n1  Открыть приёмку в кабинете\n2  Настроить службу на компьютере с ТОПАЗом\n0  Выход");
            switch(Prompt("Выберите пункт","1")){
                case "1":return Open();
                case "2":return Setup();
                default:return 0;
            }
        }catch(Exception e){
            Console.WriteLine(Describe(e));
            Console.ReadLine();
            return 1;
        }
    }

    static int Open()
    {
        Process.Start(new ProcessStartInfo(Cabinet){UseShellExecute=true});
        return 0;
    }

    [SupportedOSPlatform("windows")]
    internal static void VerifyReader()
    {
        string dir=Folder(Reader);
        Require(string.Equals(Image(Reader),Path.Combine(dir,"StationWorker.exe")+" service",StringComparison.OrdinalIgnoreCase)
            &&File.Exists(Path.Combine(dir,"reader-only.version"))&&File.ReadAllText(Path.Combine(dir,"reader-only.version"))=="1",
            "Сначала обновите основной воркер до отдельной версии чтения 0.7.0.");
    }

    [SupportedOSPlatform("windows")]
    static int Setup()
    {
        if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
            Process.Start(new ProcessStartInfo(Exe,"setup"){UseShellExecute=true,Verb="runas"});
            return 0;
        }
        using var mutex=new Mutex(true,@"Global\TopazStationWorker-Setup",out bool fresh);
        Require(fresh,"Закройте другой установщик.");
        while(true){
            Console.WriteLine("\nСоло · Служба приёмки\n1  Настроить и запустить или обновить\n2  Проверить состояние\n3  Остановить и отключить автозапуск\n0  Выход");
            try{
                switch(Prompt("Выберите пункт","0")){
                    case "1":Install();break;
                    case "2":Sc("query",Name);break;
                    case "3":
                        VerifyTarget();
                        using(var svc=new ServiceController(Name)){
                            Stop(svc);
                            Sc("config",Name,"start=","disabled");
                        }
                        Console.WriteLine("Приёмка остановлена. Выгрузка смен и каталога продолжается.");
                        break;
                    case "0":return 0;
                }
            }catch(OperationCanceledException){Console.WriteLine("Отменено.");}
            catch(Exception e){Console.WriteLine(Describe(e));}
        }
    }

    [SupportedOSPlatform("windows")]
    static void VerifyTarget()=>Require(string.Equals(Image(Name),Target+" service",StringComparison.OrdinalIgnoreCase)
        &&File.Exists(Target)&&!File.GetAttributes(Folder(Name)).HasFlag(FileAttributes.ReparsePoint),
        "Не найдена стандартная установка службы приёмки.");

    static void Sc(params string[] args)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"sc.exe")){UseShellExecute=false};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        using var proc=Process.Start(info)!;
        proc.WaitForExit();
        Require(proc.ExitCode==0,"Проверьте службу SoloReceiving.");
    }
    [SupportedOSPlatform("windows")]
    static void Stop(ServiceController svc)
    {
        svc.Refresh();
        var wait=TimeSpan.FromSeconds(60);
        if(svc.Status==ServiceControllerStatus.StartPending)svc.WaitForStatus(ServiceControllerStatus.Running,wait);
        if(svc.Status==ServiceControllerStatus.Running)svc.Stop();
        svc.WaitForStatus(ServiceControllerStatus.Stopped,wait);
    }
    [SupportedOSPlatform("windows")]
    static void Install()
    {
        VerifyReader();
        var s=Settings.Load();
        Require(DeliveryApi.ValidUrl(s.Url)&&s.Token.Length>0,"Сначала подключите кабинет в основном воркере.");
        Require(new FileInfo(Exe).Length>15_000_000 && !Exe.Equals(Target,StringComparison.OrdinalIgnoreCase),
            "Запустите скачанный SoloReceiving.exe вне папки установки.");
        var installed=Image(Name)!=null;
        if(installed)VerifyTarget();
        else Require(!Directory.Exists(Folder(Name)),"Проверьте существующую папку SoloReceiving.");
        Console.WriteLine($"Станция {s.StationId}\nБаза {s.Database}\nКабинет {s.Url}");
        if(Prompt("Приостановите запись в кабинете. Для установки службы приёмки введите YES")!="YES")return;
        Console.WriteLine("В кабинете откройте Настройки → Запись в ТОПАЗ → Выпустить ключ приёмки.");
        var key=new WriterKey(s.StationId,s.Url,Secret("Ключ приёмки для этой АЗС").Trim());
        Require(!string.Equals(key.Value,s.Token,StringComparison.OrdinalIgnoreCase),"Ключ основного воркера не подходит для приёмки.");
        using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
            Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=16384
        })key.Check(client).GetAwaiter().GetResult();
        Console.WriteLine("Кабинет подтвердил ключ приёмки.");
        if(File.Exists(Writer.LegacyPath)){
            Require(!File.Exists(Writer.PathName),"Найдено две настройки записи. Проверьте конфигурацию.");
            var old=Writer.Load(s,true)??throw new InvalidDataException("Проверьте станцию и базу в настройке 0.5.");
            using(var check=old.Connect()){}
            if(Prompt("Перенести доступ из 0.5 в службу приёмки? Введите MOVE")!="MOVE")return;
            File.Move(Writer.LegacyPath,Writer.PathName);
        }
        if(!File.Exists(Writer.PathName))ReceivingSetup.Configure(s);
        if(!File.Exists(Writer.PathName))return;
        var writer=Writer.Load(s)??throw new InvalidDataException("Настройка приёмки относится к другой станции, базе или адресу.");
        using(var check=writer.Connect()){}
        VerifyReader();
        var suffix=Guid.NewGuid().ToString("N");
        string staged=Folder(Name)+".new-"+suffix,oldDir=Folder(Name)+".old-"+suffix;
        Directory.CreateDirectory(staged);
        File.Copy(Exe,Path.Combine(staged,Name+".exe"));
        using var service=new ServiceController(Name);
        bool running=false,created=false,moved=false;
        if(installed){
            running=service.Status==ServiceControllerStatus.Running;
            Stop(service);
        }
        try{
            if(installed)Directory.Move(Folder(Name),oldDir);
            Directory.Move(staged,Folder(Name));
            moved=true;
            if(!installed){
                Sc("create",Name,"binPath=","\""+Target+"\" service","start=","auto","obj=","NT AUTHORITY\\LocalService");
                created=true;
            }else Sc("config",Name,"start=","auto");
            Sc("sidtype",Name,"unrestricted");
            key.Save(Folder(Name));
            Sc("failure",Name,"reset=","86400","actions=","restart/60000/restart/120000/restart/300000");
            service.Refresh();service.Start();
            service.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(60));
            Thread.Sleep(2000);service.Refresh();
            Require(service.Status==ServiceControllerStatus.Running,"Проверьте receiving.log.");
        }catch{
            if(installed && Directory.Exists(oldDir)){
                Stop(service);
                if(Directory.Exists(Folder(Name)))Directory.Move(Folder(Name),Folder(Name)+".failed-"+suffix);
                Directory.Move(oldDir,Folder(Name));
                if(running)service.Start();
            }else if(!installed && moved && Directory.Exists(Folder(Name))){
                if(created){
                    VerifyTarget();
                    Stop(service);
                    Sc("delete",Name);
                }
                Directory.Move(Folder(Name),Folder(Name)+".failed-"+suffix);
            }
            throw;
        }
        Console.WriteLine("Служба запущена. После свежего сигнала проверьте очередь и включите запись в кабинете.");
    }
}

[SupportedOSPlatform("windows")]
sealed class ReceivingService:ServiceBase
{
    readonly CancellationTokenSource stop=new();
    Task? work;
    public ReceivingService(){ServiceName=Program.Name;AutoLog=false;CanShutdown=true;}
    protected override void OnStart(string[] args)
    {
        Program.VerifyReader();
        var settings=Settings.Load();
        var writer=Writer.Load(settings)??throw new InvalidDataException("Проверьте доступ приёмки.");
        var key=WriterKey.Load(AppContext.BaseDirectory,writer.StationId,writer.Url);
        work=Task.Run(async ()=>{
            try{await RunLoop(writer,key,stop.Token);}
            catch(OperationCanceledException) when(stop.IsCancellationRequested){}
            catch(Exception e){Log(Program.Describe(e));Environment.Exit(1);}
        });
    }
    static void Log(string message)
    {
        try{
            var path=Path.Combine(Settings.Home,"receiving.log");
            if(File.Exists(path)&&new FileInfo(path).Length>2_000_000)File.Move(path,path+".old",true);
            File.AppendAllText(path,$"{DateTimeOffset.Now:O} {message}\n");
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    static async Task RunLoop(Writer writer,WriterKey key,CancellationToken cancel)
    {
        using var guard=new FileStream(Path.Combine(Settings.Home,"receiving.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){
            Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=512*1024
        };
        Log("Старт приёмки.");
        int delay=5;
        while(!cancel.IsCancellationRequested){
            try{
                Program.VerifyReader();
                var s=Settings.Load();
                Program.Require(Writer.Load(s)==writer&&!File.Exists(Writer.LegacyPath),"Изменились настройки станции. Проверьте подключение.");
                using(var check=writer.Connect()){}
                for(int i=0;i<5;i++){
                    if(!await Writer.Poll(client,key,cancel,writer.Apply))break;
                    File.WriteAllText(Settings.RefreshPath,"");
                    Log("Задание выполнено.");
                }
                delay=10;
            }catch(Exception e) when(!cancel.IsCancellationRequested){
                Log(Program.Describe(e));
                delay=Math.Min(120,delay*2);
            }
            await Task.Delay(TimeSpan.FromSeconds(delay),cancel);
        }
    }
    protected override void OnStop(){stop.Cancel();RequestAdditionalTime(45000);work?.Wait(TimeSpan.FromSeconds(40));}
    protected override void OnShutdown()=>OnStop();
}
