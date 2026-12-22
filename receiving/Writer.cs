using FirebirdSql.Data.FirebirdClient;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text.Json;

namespace Station;

record Writer(string StationId,string Database,string Login,string Password,string Url)
{
    internal static string LegacyPath=>Path.Combine(Settings.Home,"solo-writer-05.dpapi");
    internal static string PathName=>Path.Combine(Settings.Home,"receiving.dpapi");
    [SupportedOSPlatform("windows")]
    internal void Save()
    {
        var bytes=JsonSerializer.SerializeToUtf8Bytes(this);
        try{
            var tmp=PathName+"."+Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tmp,ProtectedData.Protect(bytes,null,DataProtectionScope.LocalMachine));
            File.Move(tmp,PathName,true);
        }finally{CryptographicOperations.ZeroMemory(bytes);}
    }

    [SupportedOSPlatform("windows")]
    internal static Writer? Load(Settings s,bool legacy=false)
    {
        var path=legacy?LegacyPath:PathName;
        if(!File.Exists(path))return null;
        var bytes=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.LocalMachine);
        try{
            var w=JsonSerializer.Deserialize<Writer>(bytes);
            return w!=null && s.StationId==w.StationId && s.Database==w.Database && s.Url==w.Url &&
                !string.Equals(w.Login.Trim(),"SYSDBA",StringComparison.OrdinalIgnoreCase)?w:null;
        }finally{CryptographicOperations.ZeroMemory(bytes);}
    }
    internal FbConnection Connect()=>TopazDb.Connect(new Settings(StationId,Database,Login,Password));
    internal static FbTransaction Begin(FbConnection db)=>db.BeginTransaction(new FbTransactionOptions{
        TransactionBehavior=FbTransactionBehavior.Write|FbTransactionBehavior.Concurrency|FbTransactionBehavior.NoWait
    });

    internal static async Task<bool> Poll(HttpClient client,Settings s,CancellationToken cancel,Func<string,JsonElement,Guid,int> apply)
    {
        Trade.Require(DeliveryApi.ValidUrl(s.Url)&&!string.IsNullOrEmpty(s.Token),"Проверьте адрес обмена.");
        var url=$"{s.Url.TrimEnd('/')}/v1/stations/{s.StationId}/jobs";
        using var request=new HttpRequestMessage(HttpMethod.Post,url){Content=JsonContent.Create(new {})};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",s.Token);
        request.Headers.Add("X-Writer-Protocol","5");
        using var res=await client.SendAsync(request,cancel);
        if(res.StatusCode==HttpStatusCode.NoContent)return false;
        res.EnsureSuccessStatusCode();
        var job=await res.Content.ReadFromJsonAsync<JsonElement>(cancel);
        var key=job.GetProperty("job").GetGuid();
        Trade.Require(job.GetProperty("station").GetString()==s.StationId&&key!=Guid.Empty,"Задание другой АЗС.");
        var kind=job.GetProperty("kind").GetString()??"";
        var body=job.GetProperty("body");
        string status="done",result;
        cancel.ThrowIfCancellationRequested();
        try{result="ТОПАЗ · ID "+apply(kind,body,key);}
        catch(Exception ex) when(ex is InvalidDataException or FbException or FormatException or InvalidOperationException or OverflowException or KeyNotFoundException){
            status="failed";
            result=ex is FbException f ? $"Firebird {f.ErrorCode}. Проверьте права, справочники и журнал." : ex is InvalidDataException ? ex.Message : "Неверные данные задания.";
        }
        using var ack=new HttpRequestMessage(HttpMethod.Put,url+"/"+key){Content=JsonContent.Create(new {status,result})};
        ack.Headers.Authorization=request.Headers.Authorization;
        using var reply=await client.SendAsync(ack,cancel);
        reply.EnsureSuccessStatusCode();
        Trade.Require(reply.Headers.TryGetValues("X-Ack-Key",out var a)&&a.SingleOrDefault()==key.ToString(),"Ожидаем подтверждение задания.");
        return status=="done";
    }
    internal int Apply(string kind,JsonElement body,Guid key)
    {
        using var db=Connect();
        using var tx=Begin(db);
        var id=new Trade(db,tx).Apply(kind,body,key);
        tx.Commit();
        return id;
    }
}
