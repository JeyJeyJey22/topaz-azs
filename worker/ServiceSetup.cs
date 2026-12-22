using Microsoft.Win32;
using System.Runtime.Versioning;
using System.Security.Principal;
using System.ServiceProcess;

namespace Station;

[SupportedOSPlatform("windows")]
static class ServiceSetup
{
    static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);
    static ServiceController Open()
    {
        if (!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
            throw new InvalidDataException("Запустите командный файл от имени администратора Windows.");
        var service = new ServiceController("TopazStationWorker");
        try { service.Refresh(); _ = service.Status; return service; }
        catch { service.Dispose(); throw new InvalidDataException("Проверьте установку службы TopazStationWorker."); }
    }
    static void Stop(ServiceController service)
    {
        service.Refresh();
        if (service.Status == ServiceControllerStatus.StartPending)
            service.WaitForStatus(ServiceControllerStatus.Running, Limit);
        if (service.Status == ServiceControllerStatus.Running) service.Stop();
        service.WaitForStatus(ServiceControllerStatus.Stopped, Limit);
    }
    static void Start(ServiceController service)
    {
        service.Start();
        service.WaitForStatus(ServiceControllerStatus.Running, Limit);
    }
    internal static void Connect(Action configure)
    {
        using var service = Open();
        configure();
        Stop(service);
        Start(service);
        Console.WriteLine("Служба запущена. Проверьте получение каталога в разделе «Магазин».");
    }
    internal static void Update()
    {
        using var service = Open();
        var dest = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "TopazStationWorker");
        var source = Environment.ProcessPath!;
        var target = Path.Combine(dest,"StationWorker.exe");
        var image = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\TopazStationWorker","ImagePath",null)?.ToString();
        Program.Require(string.Equals(image?.Replace("\"","").Trim(),target+" service",StringComparison.OrdinalIgnoreCase)
            &&File.Exists(target)&&!source.StartsWith(dest,StringComparison.OrdinalIgnoreCase)
            &&!File.GetAttributes(dest).HasFlag(FileAttributes.ReparsePoint),
            "Нестандартный путь службы. Установка остановлена до замены файлов.");
        Installer.CheckBundle();
        var settings = Settings.Load();
        Program.Require(settings.Url.Length==0 || DeliveryApi.ValidUrl(settings.Url),"Проверьте адрес кабинета перед обновлением.");
        Console.WriteLine("Станция " + settings.StationId);
        Console.WriteLine(settings.Url.Length == 0 ? "Передача отключена." : "Каталог и смены будут отправляться на " + settings.Url);
        Console.Write("Для обновления службы и сохранения действующих настроек введите YES: ");
        if (Console.ReadLine()?.Trim() != "YES") throw new OperationCanceledException();
        var suffix = Guid.NewGuid().ToString("N");
        string staged = dest + ".new-" + suffix, old = dest + ".old-" + suffix;
        Directory.CreateDirectory(staged);
        Installer.Stage(staged);
        ReaderSetup.Verify(settings);
        Stop(service);
        try
        {
            var backup=Path.Combine(Settings.Home,"backup-"+suffix);
            Directory.CreateDirectory(backup);
            foreach(var path in new[]{Settings.ConfigPath,Settings.QueuePath,Settings.QueuePath+"-wal",Settings.QueuePath+"-shm"})
                if(File.Exists(path))File.Copy(path,Path.Combine(backup,Path.GetFileName(path)));
            Directory.Move(dest,old);
            Directory.Move(staged,dest);
            Start(service);
            Thread.Sleep(2500);
            service.Refresh();
            Program.Require(service.Status==ServiceControllerStatus.Running,"Служба не запустилась.");
        }
        catch
        {
            Stop(service);
            if (Directory.Exists(old))
            {
                if (Directory.Exists(dest)) Directory.Move(dest,staged);
                Directory.Move(old,dest);
            }
            Start(service);
            throw;
        }
        Console.WriteLine("Служба обновлена. Предыдущая версия сохранена в " + old);
    }
}
