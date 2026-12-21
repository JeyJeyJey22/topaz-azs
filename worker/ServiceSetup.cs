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
        var source = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        if (!File.Exists(Path.Combine(dest,"StationWorker.exe")) || source.StartsWith(dest, StringComparison.OrdinalIgnoreCase)
            || File.GetAttributes(dest).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Запустите обновление из новой распакованной папки. Нужна стандартная установка.");
        var settings = Settings.Load();
        Console.WriteLine("Станция " + settings.StationId);
        Console.WriteLine(settings.Url.Length == 0 ? "Передача отключена." : "Каталог и смены будут отправляться на " + settings.Url);
        Console.Write("Для обновления службы и сохранения действующих настроек введите YES: ");
        if (Console.ReadLine()?.Trim() != "YES") throw new OperationCanceledException();
        var suffix = Guid.NewGuid().ToString("N");
        string staged = dest + ".new-" + suffix, old = dest + ".old-" + suffix;
        Directory.CreateDirectory(staged);
        foreach (var file in Directory.EnumerateFiles(source))
            if (Path.GetExtension(file).ToLowerInvariant() is ".dll" or ".exe" or ".json")
                File.Copy(file, Path.Combine(staged, Path.GetFileName(file)));
        foreach (var name in new[]{"StationWorker.exe","StationWorker.dll","StationWorker.runtimeconfig.json",
                "StationWorker.deps.json","FirebirdSql.Data.FirebirdClient.dll","coreclr.dll","e_sqlite3.dll"})
            if (!File.Exists(Path.Combine(staged,name))) throw new InvalidDataException("Распакуйте архив полностью.");
        Stop(service);
        try
        {
            Directory.Move(dest,old);
            Directory.Move(staged,dest);
            Start(service);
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
