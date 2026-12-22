using Microsoft.Data.Sqlite;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Station;

static class TradeChecks
{
    const string Site="0123456789abcdef0123456789abcdef";
    static readonly string TestKey=new string('a',64);
    sealed class Jobs(JsonElement body,Guid id):HttpMessageHandler
    {
        public int Attempts;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)
        {
            Trade.Require(req.Headers.Authorization?.Parameter==TestKey,"token");
            if(req.RequestUri!.AbsolutePath==$"/v1/stations/{Site}/writer/check"){
                var ok=new HttpResponseMessage(HttpStatusCode.NoContent);
                ok.Headers.Add("X-Writer-Station",Site);
                return ok;
            }
            if(req.Method==HttpMethod.Post){
                Trade.Require(req.Headers.GetValues("X-Writer-Protocol").Single()=="5","protocol");
                return new(HttpStatusCode.OK){Content=JsonContent.Create(new{station=Site,job=id,kind="bill",body})};
            }
            Trade.Require(req.RequestUri!.AbsolutePath.EndsWith("/jobs/"+id)&&req.Method==HttpMethod.Put,"ack");
            var status=await req.Content!.ReadFromJsonAsync<JsonElement>(cancel);
            Trade.Require(status.GetProperty("status").GetString()=="done","bill");
            if(++Attempts==1)throw new HttpRequestException();
            var res=new HttpResponseMessage(HttpStatusCode.NoContent);
            res.Headers.Add("X-Ack-Key",id.ToString());
            return res;
        }
    }

    internal static async Task Run()
    {
        using var db=new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var init=db.CreateCommand();
        init.CommandText="""
            CREATE TABLE dcItems(ItemID INTEGER PRIMARY KEY,ItemsGrpID,Name,FullName,UnitID,NpID,NdsID,Rem,IsService,ItemCode,FRDepartment,ExtCode,IsSet,FFDItemSignID,IsMonitoringItem);
            INSERT INTO dcItems VALUES(41,1,'Вода','Вода',1,1,1,NULL,0,'011',2,'A',0,1,0);
            CREATE TABLE dcItemUnits(ItemUnitID INTEGER PRIMARY KEY,ItemID,UnitID,Factor NUMERIC);
            CREATE TABLE dcItemCodes(ItemCodeID INTEGER PRIMARY KEY,ItemID,ItemCode);
            CREATE TABLE dcItemPrices(ItemPriceID INTEGER PRIMARY KEY,ItemID,PriceID,Value NUMERIC);
            CREATE TABLE dcPrices(PriceID,ExtCode);INSERT INTO dcPrices VALUES(1,'P');
            CREATE TABLE dcStorages(StorageID,ExtCode);INSERT INTO dcStorages VALUES(2,'S');
            CREATE TABLE dcPartners(PartnerID,ExtCode);INSERT INTO dcPartners VALUES(3,'C');
            CREATE TABLE dcNds(NdsID,Tax);INSERT INTO dcNds VALUES(1,20);
            CREATE TABLE dcNp(NpID,Tax);INSERT INTO dcNp VALUES(1,0);
            CREATE TABLE trInBillH(InBillHID INTEGER PRIMARY KEY,IsReturn,NDoc,DateDoc,PriceID,PartnerID,StorageID,Rem,WithinNDS);
            CREATE TABLE trInBillD(InBillDID INTEGER PRIMARY KEY,InBillHID,ItemID,ItemUnitID,Quantity NUMERIC,Price,Amount,NdsID,NdsAmount,NpID,NpAmount,Total NUMERIC);
            CREATE TABLE rgItemRests(ItemID,StorageID,Quantity NUMERIC);
            CREATE TRIGGER post AFTER INSERT ON trInBillD BEGIN INSERT INTO rgItemRests VALUES(NEW.ItemID,2,NEW.Quantity); END;
            """;
        init.ExecuteNonQuery();
        int Apply(string kind,JsonElement b,Guid key){
            using var tx=db.BeginTransaction();
            var result=new Trade(db,tx).Apply(kind,b,key);
            tx.Commit();return result;
        }
        var ext="S00000000000123";
        var product=JsonSerializer.SerializeToElement(new {ext,name="Тест",barcode="000041",template=41,templateName="Вода",ndsId=1,priceType=1,price=1299});
        var first=Guid.NewGuid();
        Trade.Require(Apply("product",product,first)==42&&Apply("product",product,first)==42,"product");
        var edit=JsonSerializer.SerializeToElement(new {item=42,type=1,cents=1399,expected=1299,codes=new[]{"000042"}});
        Apply("item",edit,Guid.NewGuid());Apply("item",edit,Guid.NewGuid());
        var bill=JsonSerializer.SerializeToElement(new {topaz="101",date="2026-12-22",priceType="P",partner="C",storage="S",within=true,sum="12.00",
            lines=new[]{new {item=ext,unit="@base",nds="@base",qty="1.5",price="8.00",amount="12.00",total="12.00",factor="1"}}});
        var api=new Jobs(bill,Guid.NewGuid());
        using var http=new HttpClient(api);
        var settings=new WriterKey(Site,"https://azs.solo-gsm.ru",TestKey);
        await settings.Check(http);
        Trade.Require(api.Attempts==0,"installer must not acknowledge jobs");
        try{await Writer.Poll(http,settings,default,Apply);}catch(HttpRequestException){}
        Trade.Require(await Writer.Poll(http,settings,default,Apply)&&api.Attempts==2,"replay");
        var invalid=JsonSerializer.SerializeToElement(new {item=42,type=1,cents=1499,expected=1399,codes=new[]{"011"}});
        foreach(var pair in new[]{("bill",bill),("item",invalid),("product",product)}){
            bool rejected=false;
            try{Apply(pair.Item1,pair.Item2,Guid.NewGuid());}catch(InvalidDataException){rejected=true;}
            Trade.Require(rejected,"duplicate "+pair.Item1);
        }
        init.CommandText="SELECT (SELECT SUM(Quantity) FROM rgItemRests)=1.5 AND (SELECT COUNT(*) FROM trInBillH)=1 AND (SELECT Value FROM dcItemPrices)=13.99 AND (SELECT COUNT(*) FROM dcItemCodes)=1";
        Trade.Require(Convert.ToInt32(init.ExecuteScalar())==1,"stock/rollback");
        Console.WriteLine("OK product, price, barcode, bill, stock, lost ACK, replay and rollback (SQLite)");
    }
}
