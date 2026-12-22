using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.ServiceProcess;

namespace Station;

[SupportedOSPlatform("windows")]
static class Installer
{
    const string Name="TopazStationWorker";
    static string Exe=>Environment.ProcessPath!;
    static string Dest=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Name);
    internal static void Stage(string dir)
    {
        CheckBundle();
        File.Copy(Exe,Path.Combine(dir,"StationWorker.exe"));
        File.WriteAllText(Path.Combine(dir,"reader-only.version"),"1");
    }
    internal static void CheckBundle()
    {
        Program.Require(new FileInfo(Exe).Length>15_000_000&&Exe.EndsWith(".exe",StringComparison.OrdinalIgnoreCase),
            "Нужна полная сборка StationWorker-Setup.exe.");
    }
    static void Sc(params string[] args)
    {
        var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"sc.exe")){UseShellExecute=false};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        using var p=Process.Start(info)!;
        p.WaitForExit();
        Program.Require(p.ExitCode==0,"Проверьте службу в Windows.");
    }
    static void Install(Action init,Action endpoint)
    {
        CheckBundle();
        if(ServiceController.GetServices().Any(x=>string.Equals(x.ServiceName,Name,StringComparison.OrdinalIgnoreCase))){
            ServiceSetup.Update();
            return;
        }
        Program.Require(!Directory.Exists(Dest),"В папке программы есть файлы прежней установки. Проверьте службу.");
        if(!File.Exists(Settings.ConfigPath))init();
        else ReaderSetup.Verify(Settings.Load());
        if(Settings.Load().Url.Length==0)endpoint();
        Directory.CreateDirectory(Dest);
        var path=Path.Combine(Dest,"StationWorker.exe");
        Stage(Dest);
        try{
            Sc("create",Name,"binPath=","\""+path+"\" service","start=","auto","obj=","NT AUTHORITY\\LocalService");
        }catch{
            Directory.Move(Dest,Dest+".failed-"+Guid.NewGuid().ToString("N"));
            throw;
        }
        Sc("failure",Name,"reset=","86400","actions=","restart/60000/restart/120000/restart/300000");
        Sc("start",Name);
        Console.WriteLine("Служба установлена. Служба читает смены и каталог.");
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
            Console.WriteLine("\nСОЛО · Воркер ТОПАЗа 0.7.1\n1  Установить или заменить прежнюю службу\n2  Состояние службы\n3  Подключить кабинет\n0  Выход");
            try{
                switch(Program.Prompt("Выберите пункт","0")){
                    case "1":Install(init,endpoint);break;
                    case "2":
                        Sc("query",Name);
                        var s=Settings.Load();
                        Console.WriteLine($"Станция {s.StationId}. Режим чтения.");
                        using(var q=new State(Settings.QueuePath))Console.Write(q.Summary(s.StationId));
                        break;
                    case "3":ServiceSetup.Connect(endpoint);break;
                    case "0":return 0;
                }
            }catch(OperationCanceledException){Console.WriteLine("Отменено.");}
            catch(Exception e){Console.WriteLine(Program.Describe(e));}
        }
    }
}
