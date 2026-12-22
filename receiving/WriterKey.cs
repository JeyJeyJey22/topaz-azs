using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace Station;

// Separate type: the polling client never takes the reader configuration.
sealed class WriterKey
{
    internal string StationId {get;}
    internal string Url {get;}
    internal string Value {get;}

    internal WriterKey(string stationId,string url,string value)
    {
        Program.Require(stationId.Length==32 && stationId.All(Uri.IsHexDigit)
            && DeliveryApi.ValidUrl(url) && value.Length==64 && value.All(Uri.IsHexDigit),
            "Проверьте ID станции, адрес и ключ приёмки из кабинета.");
        StationId=stationId;
        Url=url.TrimEnd('/');
        Value=value;
    }

    internal async Task Check(HttpClient client)
    {
        using var request=new HttpRequestMessage(HttpMethod.Post,$"{Url}/v1/stations/{StationId}/writer/check")
            {Content=JsonContent.Create(new {})};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",Value);
        using var reply=await client.SendAsync(request);
        Program.Require(reply.StatusCode!=HttpStatusCode.Conflict,"Сначала приостановите запись в ТОПАЗ в кабинете.");
        Program.Require(reply.StatusCode==HttpStatusCode.NoContent
            && reply.Headers.TryGetValues("X-Writer-Station",out var ids) && ids.SingleOrDefault()==StationId,
            "Кабинет не подтвердил ключ приёмки. Проверьте АЗС и выпустите отдельный ключ.");
    }

    // A fresh Program Files directory is staged on each install. Protect the file
    // before writing it, including against other LocalService processes.
    [SupportedOSPlatform("windows")]
    internal void Save(string folder)
    {
        var dir=new DirectoryInfo(Path.Combine(folder,"private"));
        Program.Require(!dir.Exists,"Каталог ключа приёмки уже существует.");
        var acl=new DirectorySecurity();
        acl.SetAccessRuleProtection(true,false);
        var service=(SecurityIdentifier)new NTAccount("NT SERVICE",Program.Name).Translate(typeof(SecurityIdentifier));
        foreach(var sid in new[]{service,new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null),
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null)})
            acl.AddAccessRule(new FileSystemAccessRule(sid,sid==service ? FileSystemRights.ReadAndExecute : FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));
        dir.Create(acl);
        var bytes=Encoding.ASCII.GetBytes(Value);
        try{
            File.WriteAllBytes(Path.Combine(dir.FullName,"writer.dpapi"),
                ProtectedData.Protect(bytes,Encoding.UTF8.GetBytes(StationId),DataProtectionScope.LocalMachine));
        }finally{CryptographicOperations.ZeroMemory(bytes);}
    }

    [SupportedOSPlatform("windows")]
    internal static WriterKey Load(string folder,string stationId,string url)
    {
        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(folder,"private","writer.dpapi")),
            Encoding.UTF8.GetBytes(stationId),DataProtectionScope.LocalMachine);
        try{return new WriterKey(stationId,url,Encoding.ASCII.GetString(bytes));}
        finally{CryptographicOperations.ZeroMemory(bytes);}
    }
}
