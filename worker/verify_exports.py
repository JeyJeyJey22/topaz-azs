"""Integration check. Distribute grouped amounts over synthetic rows, never infer real debtor IDs."""
from pathlib import Path
import tempfile, sqlite3, re, json,subprocess,sys
from decimal import Decimal as D
base=Path(__file__).resolve().parent
downloads=Path(sys.argv[1]) if len(sys.argv)>1 else Path.home()/'Downloads'
def rows(file):
    return [dict(line.strip().split(None,1) for line in block.splitlines()) for block in re.split(r'\n\s*\n',(downloads/file).read_text('utf-8-sig').strip())]
detail,shift,metadata=map(rows,['detail289.txt','shift-check.txt','topaz-schema.txt'])
assert detail[-1]['EXPORT_STATUS']=='DETAIL_COMPLETE' and shift[-1]['EXPORT_STATUS']=='SHIFT_CHECK_COMPLETE'
assert metadata[-1]['EXPORT_STATUS']=='TOPAZ_SCHEMA_COMPLETE'
tables={}
for x in metadata:
    if 'TABLE_OR_VIEW' in x:tables.setdefault(x['TABLE_OR_VIEW'],[]).append(x['COLUMN_NAME'])
sql=(base/'Reader.cs').read_text()
for query in re.findall('"""(.*?)"""',sql,re.S):
    names={a:t for t,a in re.findall(r'(?:FROM|JOIN) "([^"]+)" (\w+)',query)}
    for a,c in re.findall(r'(\w+)\."([^"]+)"',query):assert c in tables[names[a]],(a,c)
    assert query.strip().startswith('SELECT')
catalog=(base/'Catalog.cs').read_text()
shop=catalog.split('> ShopFields =',1)[1].split('};',1)[0]
used=set(re.findall(r'(?:FROM|JOIN) "(\w+)"',sql)) | set(re.findall(r'\["(\w+)"\]',shop)) | {'rgItemRests','rgItemRestsChange'}
granted=set(re.findall(r'"(\w+)"',(base/'ReaderSetup.cs').read_text().split('string[] Tables =',1)[1].split('];',1)[0]))
assert used == granted and len(used)==20 and used<=tables.keys(),(used-granted,granted-used)
print('OK 20 SELECT grants match worker queries and exported schema')
with tempfile.TemporaryDirectory() as temp:
    f=Path(temp)/'fixture.db'
    conn=sqlite3.connect(f)
    for t,fields in tables.items():
        conn.execute('CREATE TABLE "'+t+'" ('+', '.join('"'+n+'"' for n in fields)+')')
    def insert(t,**fields):
        assert all(k in tables[t] for k in fields)
        conn.execute('INSERT INTO "'+t+'" ('+', '.join('"'+n+'"' for n in fields)+') VALUES ('+', '.join('?'*len(fields))+')',list(fields.values()))
    for num,prefix in [(289,'SHIFT_'),(250,'SHOP_')]:
        info=next(x for x in detail if prefix+'START' in x)
        insert('sysSessions',SessionID=num,SessionNum=num,StartDateTime=info[prefix+'START'],EndDateTime=info[prefix+'END'],Deleted=0,RegFault=0)
    tanks={x['SHIFT_TANK_ID']:x for x in shift if 'SHIFT_TANK_ID'in x}
    fuels={x['TANK_ID']:int(x['FUEL_ID']) for x in shift if 'TANK_ID' in x}
    for tid,t in tanks.items():
        insert('flSesTanks',SessionID=289,TankID=int(tid),TankNum=int(t['TANK_NUM']),FuelName=t['FUEL_NAME'],StartFuelVolume=t['START_VOLUME'],ReceptVolume=0,PumpVolume=t['PUMP_VOLUME'],InDuctVolume=0,OutDuctVolume=0,LossVolume=0,SurplusVolume=0)
    index=0
    for m in {x['PAY_CODE']:x['PAY_NAME'] for x in detail if 'PAY_CODE' in x}.items():
        insert('dcPaymentModes',PaymentModeID=int(m[0]),Name=m[1])
    for row in detail:
        if 'PAY_CODE' not in row:continue
        n=int(row['ORDER_COUNT'])
        for i in range(n):
            def part(k):
                q,r=divmod(int(D(row[k])*100),n)
                return str(D(q+(i<r))/100)
            index+=1
            mode=int(row['PAY_CODE'])
            tid=row['TANK_ID']
            insert('flOrders',SessionID=289,OrderID=index,OrderNum=index,DateTime=detail[0]['SHIFT_START'],TankID=int(tid),FuelID=fuels[tid],HoseID=1,PaymentModeID=mode,VolumeOrdered=part('REQUESTED'),Volume=part('RECORDED'),Amount=part('ORDER_AMOUNT'),Price=row['ORDER_PRICE'],StatusOrder=int(row['FUEL_STATUS']),AmountCash=part('CASH_AMOUNT'),AmountCashless=part('NONCASH_AMOUNT'),AmountDiscount=0,AmountBonuses=0,AgentID=index)
            insert('rgFuels',SessionID=289,FuelRegID=index,DocTypeID=6,DocID=index,TankID=int(tid),FuelID=fuels[tid],Volume='-'+part('RECORDED'))
            if mode==105:
                pid=9001+index%2
                insert('dcAgents',AgentID=index,PartnerID=pid)
                insert('rgDebts',RgDebtID=index,DocTypeID=6,DocID=index,PartnerID=pid,Amount=part('ORDER_AMOUNT'))
    for v in detail:
        if 'CASH_ID' in v:
            insert('rgCashes',RgCashID=int(v['CASH_ID']),SessionID=289,DocTypeID=6,DocID=0,CashID=int(v['CASH_ID']),Amount=v['REGISTER_AMOUNT'])
    shop=next(r for r in detail if 'SHOP_HEAD_STATUS' in r)
    lines=next(r for r in detail if 'SHOP_LINE_STATUS' in r)
    insert('trFastTradeH',SessionID=250,FastTradeHID=7,DateDoc='2026-11-13 18:20:00',StorageID=int(shop['STORAGE_ID']),PaymentModeID=int(shop['PAY_MODE']),Status=int(shop['SHOP_HEAD_STATUS']),IsReturn=int(shop['RETURN_FLAG']),AmountCash=0,AmountCashless=0,AmountDiscount=0,AmountBonuses=0)
    for i in range(int(lines['LINE_COUNT'])):
        price=str(D(lines['LINE_TOTAL'])/int(lines['LINE_COUNT']))
        insert('trFastTradeD',FastTradeHID=7,FastTradeDID=i,ItemID=500+i,ItemUnitID=i,Quantity=1,Price=price,Total=price,NdsAmount=0)
    for t,fields in re.findall(r'\["(\w+)"\] = "([\w ]+)"',(base/'Catalog.cs').read_text()):
        assert set(fields.split()) <= set(tables[t]), t
    insert('dcItems',ItemID=500,Name='Вода',ItemCode='00012')
    insert('dcItems',ItemID=501,Name='Сок',ItemCode='00013')
    insert('dcItems',ItemID=502,Name='Без продаж')
    for i,code in enumerate(['00012','00013','01234']):
        insert('dcItemCodes',ItemCodeID=i,ItemID=500,ItemCode=code)
    for i in [1,2]:
        insert('dcPrices',PriceID=i,Name='Тип '+str(i))
        insert('dcItemPrices',ItemPriceID=i,ItemID=500,PriceID=i,Value=42.75*i)
    insert('dcStorages',StorageID=2,Name='Основной')
    insert('dcPartners',PartnerID=10,Name='Поставщик',Account='SECRET')
    for t,store,q in [('rgItemRests',2,5),('rgItemRests',2,-1.125),('rgItemRests',3,2),('rgItemRestsChange',2,4)]:
        insert(t,ItemID=500,StorageID=store,Quantity=q)
    conn.commit();conn.close()
    subprocess.run(['dotnet',str(base/'bin/Release/net10.0/StationWorker.dll'),'fixture',str(f),'0'],cwd=temp,check=True,stdout=subprocess.PIPE)
    folder, = Path(temp).glob('catalog-*')
    summary=(folder/'summary.txt').read_text('utf-8-sig')
    raw=(folder/'catalog.json').read_text()
    assert 'SECRET' not in raw and 'Поставщик' not in summary
    assert 'Кодов у нескольких карточек — 1' in summary and 'Карточек без явной цены — 2' in summary
    catalog=json.loads(raw,parse_float=D)
    assert catalog['StockStatus']=='unverified'
    data=catalog['Tables']
    assert len(data['dcItems'])==3 and data['dcItems'][0]['ItemCode']=='00012'
    assert len(data['dcItemCodes'])==3 and len(data['dcItemPrices'])==2
    assert [r['QuantitySum'] for r in data['rgItemRests']]==[D('3.875'),2]
    assert data['rgItemRestsChange'][0]['QuantitySum']==4
    print('OK catalog. Codes, collisions, unsold items, prices, privacy, separate stock totals.')
    def read(num):
        return json.loads(subprocess.check_output(['dotnet',str(base/'bin/Release/net10.0/StationWorker.dll'),'fixture',str(f),str(num)]),parse_float=D)
    web=read(-1)
    assert 'dcPartners' not in web['tables'] and len(web['tables'])==10
    assert web['tables']['dcItems'][0]['ItemCode']=='00012'
    if '--shop-json' in sys.argv:
        Path(sys.argv[sys.argv.index('--shop-json')+1]).write_bytes(subprocess.check_output(['dotnet',str(base/'bin/Release/net10.0/StationWorker.dll'),'fixture',str(f),'-1']))
    modes=web['tables']['dcPaymentModes']
    assert modes and all(set(m)=={'PaymentModeID','Name'} for m in modes)
    conn=sqlite3.connect(f)
    insert('dcPaymentModes',PaymentModeID=106,Name='Возврат наличными')
    insert('dcPaymentModes',PaymentModeID=107,Name='Возврат Картой')
    conn.commit();conn.close()
    latest={row['PaymentModeID']:row['Name'] for row in read(-1)['tables']['dcPaymentModes']}
    assert latest[106]=='Возврат наличными' and latest[107]=='Возврат Картой'
    print('OK reread payment directory including new modes before any sale')
    s=read(289)
    g=s['fuelGroups']
    assert sum(x['count'] for x in g)==26 and sum(x['amount'] for x in g)==D('61695.37')
    assert sum(x['volume'] for x in g)==D('752.46')
    assert [x['amount'] for x in g]==list(map(D,['1996.70','19698.58','8260.09','31740.00']))
    assert all(x['state']=='matched' for x in s['statementCharges'])
    assert len(s['statementCharges'])==6 and sum(x['amount'] for x in s['statementCharges'])==31740
    assert len(set(x['partnerId'] for x in s['statementCharges']))==2
    assert not s['warnings'] and len(s['data']['tanks'])==5
    assert sum(x['amount'] for x in s['data']['cash'])==D('10256.79')
    print('OK 289. Aggregates reproduced. Synthetic detail and two synthetic partners.')
    shop=read(250)
    assert shop['data']['shop'][0]['status']==-1 and 'check_shop_status' in shop['warnings']
    assert sum(x['total'] for x in shop['data']['lines'])==275 and len(shop['data']['lines'])==2
    print('OK 250. Document marked for review, two lines, total 275.')
