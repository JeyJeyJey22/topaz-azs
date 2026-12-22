"""Local-only fixture. Create a fresh station and exercise the complete web queue."""
import json,uuid,sys
from urllib.request import Request,urlopen
from urllib.error import HTTPError
from cabinet_client import Client,url,user,password

admin=Client()
admin.login(user,password)
worker=uuid.uuid4().hex
admin.station=admin.req('stations',dict(name='Приёмка '+worker[:8]))['id']
token=admin.req('link',{'worker':worker})['token']
def send(path='/jobs',payload=None,method='POST',status=204,headers=None):
 try:
  r=urlopen(Request(url+'/v1/stations/'+worker+path,json.dumps(payload or {}).encode(),
   {'Accept':'application/json','Authorization':'Bearer '+token,'Content-Type':'application/json','X-Writer-Protocol':'5',**(headers or {})},method=method))
 except HTTPError as e:r=e
 assert r.status==status,(r.status,r.read()[:150])
 if status==200:return json.load(r)
shop=json.load(open(sys.argv[sys.argv.index('--shop-json')+1]))
shop['stationId']=worker
shop['tables']['dcItems'][0].update(NdsID=1,ExtCode='ABC')
def snapshot(n):
 send('/catalog',shop,'PUT',headers={'X-Catalog-Revision':str(n),'Idempotency-Key':worker+'-catalog-'+str(n)})
snapshot(1)
product=dict(name='Кофе',price=15020,priceType=1,template=500,barcode='0012345',auto=True)
admin.req('outbound',dict(enabled=True),409)
send(headers={'X-Writer-Protocol':'4'})
admin.req('outbound',dict(enabled=True))
admin.req('intake',product,409)
send()
admin.req('intake',dict(product,barcode='01234'),409)
admin.req('intake',dict(product,barcode='abc xyz'),422)
card=admin.req('intake',product)
assert card['delivery']=='queued' and card['codes']==['0012345']
admin.req('intake',product,409)
admin.req('item',dict(item=500,name='Вода',price=100,unit='шт.',price_type=1,codes=['0012345'],auto=True),409)
line=dict(name=card['name'],item=card['ext'],unit='@base',nds='@base',qty='1.5',factor='1',price='8.00',total='12.00')
bill=dict(number='48',topaz='381',date='2026-12-01',supplier='Тест',partner='12',storage='2',priceType='1',within=True,auto=True,lines=[line])
admin.req('bills',bill)
admin.req('bills',bill,409)
send(headers={'X-Writer-Protocol':'4'})
for kind in ['product','bill']:
 job=send(status=200)
 assert job['kind']==kind and send(status=200)==job
 if kind=='bill':
  assert job['body']['lines'][0]['item']==card['ext'] and job['body']['sum']=='12.00'
 else:assert job['body']['barcode']=='0012345'
 for i in range(2):send('/jobs/'+job['job'],dict(status='done',result='test'),'PUT')
send()
row=admin.req('bills')[0]
assert row['delivery']=='done'
admin.req('bills/'+str(row['id'])+'/xml',{},409)
admin.req('bills/'+str(row['id'])+'/send',{},409)
assert admin.req('dashboard')['pending'][0]['delivery']=='done'
shop['tables']['dcItems'].append(dict(ItemID=504,Name=card['name'],ItemCode='0012345',ExtCode=card['ext']))
snapshot(2)
assert not admin.req('dashboard')['pending']
admin.req('outbound',dict(enabled=False))
card=admin.req('intake',dict(product,barcode='004567',auto=False))
admin.req('bills',dict(bill,number='49',topaz='382',lines=[dict(line,item=card['ext'])],auto=False))
send()
admin.req('outbound',dict(enabled=True))
send()
bid=str(admin.req('bills')[0]['id'])
admin.req('bills/'+bid+'/send',{},409)
admin.req('intake/'+str(-card['item'])+'/send',{})
admin.req('bills/'+bid+'/send',{})
job=send(status=200)
assert job['kind']=='product'
send('/jobs/'+job['job'],dict(status='failed',result='test'),'PUT')
send()
assert admin.req('bills')[0]['delivery']=='failed'
print('OK station, duplicate codes and bills, legacy guard, product before bill, ACK replay, catalog, manual send')
