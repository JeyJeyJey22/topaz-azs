worker=uuid.uuid4().hex
token=req('/api/link',{'worker':worker})['token']
def send(n,b,status=204,t=token):
 key=f'{worker}-10001-{n}'
 hdrs=req('/v1/stations/'+worker+'/shifts/10001',b,status,'PUT',{'Authorization':'Bearer '+t,'Idempotency-Key':key,'X-Shift-Revision':str(n)})
 if status==204:assert hdrs['X-Ack-Key']==key
d=dict(shift=dict(id=10001,number=10001,start='2026-12-01T08:00:00',end='2026-12-01T10:00:00',fault=0,deleted=0),tanks=[],shop=[],lines=[],receipts=[],cash=[],fuel=[dict(id=11,number=11,at='2026-12-01T08:20:00',mode=105,modeName='Ведомость',tankId=1,fuelId=1,status=0,ordered=10,volume=10,amount=123.45,agentPartnerId=998)],movements=[dict(id=15,kind=6,docId=11,tankId=1,fuelId=1,volume=-10)],debtRows=[dict(id=5,orderId=11,partnerId=998,amount=123.45)])
body=dict(schema=1,stationId=worker,data=d,statementCharges=[dict(orderId=11,partnerId=998,amount=123.45,state='matched',reason='matched')],warnings=[],fuelGroups=[])
send(1,body,401,'invalid')
send(1,body)
send(1,body)
send(1,dict(body,warnings=['changed']),409)
send(2,dict(body,statementCharges=[]),422)
assert req('/api/dashboard')['partners'][0]['charged']==12345
assert req('/api/dashboard')['shifts'][0]['groups'][0]['amount']==12345
req('/api/partner',dict(pid=998,name='test',opening=700))
pay=dict(pid=998,amount=2000,paid='2026-12-02',request_id=str(uuid.uuid4()))
req('/api/payment',pay);req('/api/payment',pay)
db=req('/api/dashboard')
assert db['partners'][0]['paid']==2000
req('/api/payments/'+str(db['payments'][0]['id'])+'/void',{})
send(2,dict(body,statementCharges=[dict(body['statementCharges'][0],state='review',reason='check_order')]))
send(1,body)
p=req('/api/dashboard')['partners'][0]
assert p['paid']==0 and p['charged']==0 and p['opening']==700
req('/api/item',dict(item=1,name='item',unit='шт.',barcode='000001',price=4800))
req('/api/stock',dict(item=1,warehouse=2,qty=2000,kind='opening',reference='test',date='2026-12-02',request_id=str(uuid.uuid4())))
assert req('/api/dashboard')['stock'][0]['qty']==2000
print('revision / rejected mismatch / correction / opening / payment / cancellation / stock OK')
if '--shop-json' in sys.argv:
 from copy import deepcopy
 shop=json.load(open(sys.argv[sys.argv.index('--shop-json')+1]))
 shop['stationId']=worker
 def putcat(n,body,status=204,t=token):
  key=f'{worker}-catalog-{n}'
  hdrs=req('/v1/stations/'+worker+'/catalog',body,status,'PUT',{'Authorization':'Bearer '+t,'Idempotency-Key':key,'X-Catalog-Revision':str(n)})
  if status==204:assert hdrs['X-Ack-Key']==key
 putcat(1,shop,401,'invalid')
 putcat(1,dict(shop,stationId='bad'),422)
 putcat(1,shop)
 putcat(1,shop)
 snapshot=req('/api/dashboard')['catalog']
 assert len(snapshot['items'])==3 and snapshot['items'][0]['codes']==['00012','00013','01234']
 assert snapshot['items'][0]['prices']==[dict(type=1,price=4275),dict(type=2,price=8550)]
 assert snapshot['stock'][0]==dict(item=500,warehouse=2,rests=3875,changes=4000)
 assert snapshot['stock'][1]['changes'] is None
 req('/api/stock',dict(item=500,warehouse=2,qty=3000,kind='opening',reference='synthetic',date='2026-12-03',request_id=str(uuid.uuid4())))
 req('/api/item',dict(item=500,name='Вода вручную',unit='шт.',barcode='00012',price=6000))
 bad=deepcopy(shop)
 bad['tables']['dcItems']=[]
 putcat(2,bad,422)
 bad=deepcopy(shop)
 bad['tables']['rgItemRests'][0]['QuantitySum']=1.2345
 putcat(2,bad,422)
 bad=deepcopy(shop)
 del bad['tables']['dcPrices']
 putcat(2,bad,422)
 newer=deepcopy(shop)
 newer['tables']['dcItemPrices'][0]['Value']=50.05
 newer['tables']['rgItemRests'][0]['QuantitySum']=-1.375
 putcat(1,newer,409)
 putcat(2,newer)
 putcat(1,shop,409)
 db=req('/api/dashboard')
 assert len(db['stock'])==2 and next(r for r in db['items'] if r['item']==500)['price']==6000
 assert db['catalog']['stock'][0]['rests']==-1375 and db['catalog']['items'][0]['prices'][0]['price']==5005
 assert db['catalog']['stock'][0]['changes']==4000
 print('Worker payload / token / duplicate / stale / incomplete / prices / stock / manual items OK')
