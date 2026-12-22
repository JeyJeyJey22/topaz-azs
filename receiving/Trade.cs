using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Station;

// Each instance is bound to ONE transaction. Never change stock registers directly.
sealed class Trade(DbConnection db, DbTransaction tx)
{
    internal static void Require(bool ok,string reason)
    {
        if (!ok) throw new InvalidDataException(reason);
    }
    DbCommand Sql(string sql,params object[] args)
    {
        var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText=sql;
        for(int i=0;i<args.Length;i++){
            var p=cmd.CreateParameter();
            p.ParameterName="@p"+i;
            p.Value=args[i];
            cmd.Parameters.Add(p);
        }
        return cmd;
    }
    internal object[]? Row(string sql,params object[] args)
    {
        using var cmd=Sql(sql,args);
        using var r=cmd.ExecuteReader();
        if(!r.Read())return null;
        var values=new object[r.FieldCount];
        r.GetValues(values);
        Require(!r.Read(),"Неоднозначная ссылка в ТОПАЗе. Проверьте коды и единицы.");
        return values;
    }
    object[] One(string reason,string sql,params object[] args)=> Row(sql,args)??throw new InvalidDataException(reason);
    void Run(string sql,params object[] args)
    {
        using var cmd=Sql(sql,args);
        cmd.ExecuteNonQuery();
    }
    int Insert(string table,string key,string fields,params object[] values)
    {
        var names=fields.Split(' ');
        Require(names.Length==values.Length,"Неверная структура записи.");
        var columns=string.Join(",",names.Select(n=>"\""+n+"\""));
        var args=string.Join(",",names.Select((_,i)=>"@p"+i));
        using var cmd=Sql($"INSERT INTO \"{table}\" ({columns}) VALUES ({args}) RETURNING \"{key}\"",values);
        int id=Int(cmd.ExecuteScalar()??DBNull.Value);
        Require(id>0,"ТОПАЗ не назначил ID. Проверьте генераторы и триггеры.");
        return id;
    }
    static int Int(object n)=>Convert.ToInt32(n,CultureInfo.InvariantCulture);
    static decimal Dec(object v)=>Convert.ToDecimal(v,CultureInfo.InvariantCulture);
    static decimal Money(decimal v)=>Math.Round(v,2,MidpointRounding.AwayFromZero);
    static string Text(JsonElement b,string k)=>b.GetProperty(k).GetString()??"";
    static int Id(JsonElement b,string k)=>b.GetProperty(k).GetInt32();
    int Lookup(string table,string key,string code)
    {
        var opt=code.StartsWith("@id:",StringComparison.Ordinal);
        return Int(One($"В {table} нет однозначной ссылки. Проверьте внешние коды.",
            $"SELECT \"{key}\" FROM \"{table}\" WHERE \"{(opt?key:"ExtCode")}\"=@p0",
            opt?int.Parse(code[4..],CultureInfo.InvariantCulture):code)[0]);
    }

    bool Code(int id,string code)
    {
        Require(code.Length is >0 and <=40&&!code.Any(char.IsControl),"Проверьте длину штрихкода.");
        var owner=Row("SELECT \"ItemID\" FROM \"dcItems\" WHERE \"ItemCode\"=@p0 UNION SELECT \"ItemID\" FROM \"dcItemCodes\" WHERE \"ItemCode\"=@p1",code,code);
        Require(owner==null||Int(owner[0])==id,"Штрихкод уже закреплён за другим товаром.");
        return owner!=null;
    }
    void Price(int id,int type,int cents,int? expected)
    {
        Require(cents is >0 and <=1000000000,"Недопустимая цена.");
        const string select="SELECT \"Value\" FROM \"dcItemPrices\" WHERE \"ItemID\"=@p0 AND \"PriceID\"=@p1";
        var prior=Row(select,id,type);
        decimal value=cents/100m;
        if(prior!=null&&Dec(prior[0])==value)return;
        Require(prior==null?expected==null:Dec(prior[0])*100==expected,"Цена на кассе изменилась. Сверьте каталог.");
        if(prior==null)Insert("dcItemPrices","ItemPriceID","ItemID PriceID Value",id,type,value);
        else Run("UPDATE \"dcItemPrices\" SET \"Value\"=@p0 WHERE \"ItemID\"=@p1 AND \"PriceID\"=@p2 AND \"Value\"=@p3",value,id,type,Dec(prior[0]));
        Require(Dec(One("Цена не сохранена.",select,id,type)[0])==value,"Цена не совпала после записи.");
    }
    int Product(JsonElement b,string marker)
    {
        var ext=Text(b,"ext");var name=Text(b,"name");var code=Text(b,"barcode");
        Require(Regex.IsMatch(ext,@"\AS[A-F0-9]{14}\z")&&name.Length is >0 and <=128,"Проверьте новую карточку.");
        var existing=Row("SELECT \"ItemID\",\"Rem\" FROM \"dcItems\" WHERE \"ExtCode\"=@p0",ext);
        if(existing!=null){
            Require(existing[1].ToString()==marker&&Code(Int(existing[0]),code),"Внешний код занят. Проверьте товар.");
            return Int(existing[0]);
        }
        Require(!Code(-1,code),"Штрихкод уже занят.");
        var t=One("Не найден обычный товар-образец без маркировки.",
            "SELECT \"ItemsGrpID\",\"UnitID\",\"NpID\",\"NdsID\",\"FRDepartment\",\"FFDItemSignID\",\"Name\" FROM \"dcItems\" WHERE \"ItemID\"=@p0 AND \"IsService\"=0 AND \"IsSet\"=0 AND \"IsMonitoringItem\"=0",Id(b,"template"));
        Require(t[6].ToString()?.Trim()==Text(b,"templateName") && Int(t[3])==Id(b,"ndsId"),"Образец изменился. Проверьте наименование и ставку.");
        int id=Insert("dcItems","ItemID","ItemsGrpID Name FullName UnitID NpID NdsID Rem IsService ItemCode FRDepartment ExtCode IsSet FFDItemSignID IsMonitoringItem",
            t[0],name,name,t[1],t[2],t[3],marker,0,code,t[4],ext,0,t[5],0);
        if(Row("SELECT \"ItemUnitID\" FROM \"dcItemUnits\" WHERE \"ItemID\"=@p0 AND \"UnitID\"=@p1 AND \"Factor\"=1",id,t[1])==null)
            Insert("dcItemUnits","ItemUnitID","ItemID UnitID Factor",id,t[1],1m);
        Require(Code(id,code),"Код не сохранился.");
        Price(id,Id(b,"priceType"),Id(b,"price"),null);
        return id;
    }

    int Edit(JsonElement b)
    {
        int id=Id(b,"type");int item=Id(b,"item");
        One("Нет товара для обновления.","SELECT \"ItemID\" FROM \"dcItems\" WHERE \"ItemID\"=@p0 AND \"IsService\"=0",item);
        Price(item,id,Id(b,"cents"),b.GetProperty("expected").ValueKind==JsonValueKind.Null?null:Id(b,"expected"));
        foreach(var c in b.GetProperty("codes").EnumerateArray()){
            var code=c.GetString()??"";
            if(!Code(item,code))Insert("dcItemCodes","ItemCodeID","ItemID ItemCode",item,code);
            Require(Code(item,code),"Код не сохранился.");
        }
        return item;
    }

    decimal Stock(int storage,int item)=>Dec(One("Нет регистра остатков.",
        "SELECT COALESCE(SUM(\"Quantity\"),0) FROM \"rgItemRests\" WHERE \"StorageID\"=@p0 AND \"ItemID\"=@p1",storage,item)[0]);

    int Bill(JsonElement b,string marker)
    {
        var date=DateTime.ParseExact(Text(b,"date"),"yyyy-MM-dd",CultureInfo.InvariantCulture);
        int number=int.Parse(Text(b,"topaz"),CultureInfo.InvariantCulture);
        var existing=Row("SELECT \"InBillHID\",\"Rem\" FROM \"trInBillH\" WHERE \"NDoc\"=@p0 AND \"DateDoc\">=@p1 AND \"DateDoc\"<@p2",number,date,date.AddDays(1));
        if(existing!=null){
            Require(existing[1].ToString()==marker,"Такой номер накладной за день уже занят. Проверьте журнал ТОПАЗа.");
            return Int(existing[0]);
        }
        var storage=Lookup("dcStorages","StorageID",Text(b,"storage"));
        var partner=Lookup("dcPartners","PartnerID",Text(b,"partner"));
        var price=Lookup("dcPrices","PriceID",Text(b,"priceType"));
        var within=b.GetProperty("within").GetBoolean();
        int hid=Insert("trInBillH","InBillHID","IsReturn NDoc DateDoc PriceID PartnerID StorageID Rem WithinNDS",0,number,date,price,partner,storage,marker,within?1:0);
        var expected=new Dictionary<int,decimal>();
        decimal sum=0;
        foreach(var l in b.GetProperty("lines").EnumerateArray()){
            var item=Lookup("dcItems","ItemID",Text(l,"item"));
            var data=One("Товар не найден или является услугой.","SELECT \"UnitID\",\"NdsID\",\"NpID\" FROM \"dcItems\" WHERE \"ItemID\"=@p0 AND \"IsService\"=0",item);
            var unit=Text(l,"unit")=="@base"?Int(data[0]):Lookup("dcUnits","UnitID",Text(l,"unit"));
            var nds=Text(l,"nds")=="@base"?Int(data[1]):Lookup("dcNds","NdsID",Text(l,"nds"));
            decimal qty=Dec(Text(l,"qty")),factor=Dec(Text(l,"factor")),cost=Dec(Text(l,"price")),total=Dec(Text(l,"total"));
            var u=One("Не найдена единица с нужным коэффициентом.","SELECT \"ItemUnitID\" FROM \"dcItemUnits\" WHERE \"ItemID\"=@p0 AND \"UnitID\"=@p1 AND \"Factor\"=@p2",item,unit,factor);
            decimal rate=Dec(One("Проверьте НДС.","SELECT \"Tax\" FROM \"dcNds\" WHERE \"NdsID\"=@p0",nds)[0]);
            decimal np=Dec(One("Проверьте налог с продаж.","SELECT \"Tax\" FROM \"dcNp\" WHERE \"NpID\"=@p0",data[2])[0]);
            Require(qty>0&&factor>0&&cost>=0&&rate>=0&&np==0,"Неподдерживаемые параметры товара или налог с продаж.");
            decimal amount=Money(qty*cost),tax=Money(amount*rate/(within?100+rate:100));
            Require(amount==Dec(Text(l,"amount"))&&total==(within?amount:amount+tax),"Сумма строки расходится с ценой, количеством или НДС.");
            if(!expected.ContainsKey(item))expected[item]=Stock(storage,item);
            expected[item]+=qty*factor;
            Insert("trInBillD","InBillDID","InBillHID ItemID ItemUnitID Quantity Price Amount NdsID NdsAmount NpID NpAmount Total",
                hid,item,u[0],qty,cost,amount,nds,tax,data[2],0m,total);
            sum+=total;
        }
        Require(expected.Count>0&&sum==Dec(Text(b,"sum")),"Итог накладной не совпал.");
        if(expected.Any(x=>Stock(storage,x.Key)!=x.Value))
            Run("EXECUTE PROCEDURE \"trDoInBill\" (@p0)",hid);
        foreach(var x in expected)Require(Stock(storage,x.Key)==x.Value,"Не подтверждён приход в регистре ТОПАЗа. Документ отменён.");
        var saved=One("Не найдены строки.","SELECT COUNT(*),SUM(\"Total\") FROM \"trInBillD\" WHERE \"InBillHID\"=@p0",hid);
        Require(Int(saved[0])==b.GetProperty("lines").GetArrayLength()&&Dec(saved[1])==sum,"Проверьте итог в ТОПАЗе.");
        return hid;
    }

    internal int Apply(string kind,JsonElement b,Guid job)
    {
        string marker="SOLO/"+job.ToString("N");
        return kind switch {
            "product"=>Product(b,marker),
            "item"=>Edit(b),
            "bill"=>Bill(b,marker),
            _=>throw new InvalidDataException("Неизвестный тип задания.")
        };
    }
}
