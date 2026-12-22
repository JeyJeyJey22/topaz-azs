"""Use an isolated cabinet on 8785 with tests/import.py summaries loaded."""
import json,uuid,secrets
from urllib.request import Request,urlopen
from cabinet_client import Client,url,user,password

a=Client()
a.req('summary',status=401)
a.login(user,password)
suffix=uuid.uuid4().hex[:6]
first,second,third=[a.req('stations',dict(name=n+' '+suffix))['id'] for n in ['Запад','Восток','Юг']]
def query(day='2026-12-19',to=None,ids=(),csv=False):
 return ('summary/csv' if csv else 'summary')+'?from='+day+'&to='+(to or day)+''.join('&sites[]='+str(id) for id in ids)
def row(id,at,tank,mode,volume,amount,status=0):
 names={101:'Наличные',103:'Картой',104:'Без чека',105:'Ведомость'}
 return dict(id=id,number=id,at=at,tankId=tank,fuelId=1,mode=mode,modeName=names[mode],
             amount=amount,ordered=200,volume=volume,status=status)
def send(site,grade,orders,extra=False):
 a.station=site
 worker=uuid.uuid4().hex
 token=a.req('link',{'worker':worker})['token']
 tanks=[dict(id=i,number=i,fuel=name,start=1000,received=0,pumped=0,inDuct=0,outDuct=0,loss=0,surplus=0) for i,name in enumerate([grade,'ДТ','Аи95'],1)]
 body=dict(schema=1,stationId=worker,statementCharges=[dict(orderId=o['id'],partnerId=9,amount=o['amount'],state='review',reason='shift_not_final') for o in orders if o['mode']==105],
            warnings=[],fuelGroups=[],data=dict(shift=dict(id=555,number=555,start='2026-12-18T19:00:00',end=None,fault=0,deleted=0),
            tanks=tanks,shop=[],lines=[],receipts=[],cash=[],fuel=orders,movements=[],debtRows=[]))
 def put(n,sid=555):
  headers={'Content-Type':'application/json','Authorization':'Bearer '+token,'X-Shift-Revision':str(n),'Idempotency-Key':worker+'-'+str(sid)+'-'+str(n)}
  with urlopen(Request(url+'/v1/stations/'+worker+'/shifts/'+str(sid),json.dumps(body).encode(),headers,method='PUT')) as response:assert response.status==204
 put(1)
 body['data']['fuel'][0]['amount']=9999
 put(2)
 if extra:
  body['data']['shift'].update(id=556,number=556,start='2026-12-20T08:00:00')
  body['data']['fuel']=[row(10,'2026-12-20T09:30:00',1,101,2,145)]
  body['statementCharges']=[]
  put(1,556)
 return put
at='2026-12-19T13:15:00'
send(first,'Аи92',[
 row(1,'2026-12-18T23:59:59',1,101,2,123),row(2,'2026-12-19T00:00:00',1,103,10.01,690.11),
 row(3,'2026-12-19T23:59:59.999',2,104,4.2,419.58),row(4,'2026-12-20T00:00:00',1,101,2,140),
 row(5,at,2,101,5,333,1),row(6,at,2,104,0,234),row(7,at,3,105,6,479.4)],extra=True)
send(second,'АИ-92',[row(1,'2026-12-18T23:59:59',1,103,5,299),row(2,at,1,101,10,700),row(3,at,1,103,1.01,70.99)])
a.station=1
both=a.req(query(ids=[first,second]))
assert both['total']==dict(count=5,amount=236008,volume=3122),both
assert [g['name'] for g in both['grades']]==['АИ-92','АИ-95','ДТ']
assert both['grades'][0]['volume']==2102
assert len(both['rows'])==4 and both['rows'][0]['amount']==76110
assert {p['name'] for p in both['payments']}=={'Ведомость','Без чека','Картой','Наличные'}
assert both['sites'][0]['rows'][0]['amount']==69011
assert a.req(query(ids=[first]))['total']['count']==3
assert a.req(query(ids=[third]))['total']['count']==0
assert a.req(query('2026-12-18',ids=[first]))['total']['amount']==999900
assert a.req(query('2026-12-19','2026-12-20',ids=[second,first,third]))['total']['count']==7
night=a.req(query('2026-12-20',ids=[first]))
assert [s['number'] for s in night['sessions']]==[556,555]
assert [s['total']['amount'] for s in night['sessions']]==[14500,14000]
assert night['total']['count']==2 and night['total']['amount']==28500
assert a.req(query('2026-12-21',ids=[1]))['total']['amount']==6169537
assert a.req(query('2026-12-21',ids=[1]))['sites'][0]['summaries']==1
a.req(query('2026-12-19','2026-12-17'),status=422)
a.req(query('2026-02-31'),status=422)
a.req(query(ids=[second,second]),status=422)
a.req(query(ids=[999999]),status=403)
csv=a.req(query(ids=[first,second],csv=True))
assert '2 289' not in csv and '2360,08' in csv and '31,22' in csv and 'Ведомость' in csv
a.station=second
assert 'сводного отчета' in a.req('audit?area=reports')['rows'][0]['action']
role=a.req('roles',dict(name='Аналитик '+suffix,rights=['reports.view']))['id']
profile=dict(login='report'+suffix,name='Аналитик',active=True,role_id=role,rights=['reports.view'],station_ids=[first,third],password=secrets.token_urlsafe(16))
uid=a.req('employees',profile)['id']
s=Client()
s.login(profile['login'],profile['password'])
allowed=s.req(query())
assert [r['id'] for r in allowed['sites']]==[first,third] and allowed['total']['count']==3
s.req(query(ids=[first,second]),status=403)
s.req(query(csv=True),status=403)
a.req('employees/'+str(uid),dict(profile,rights=['reports.view','reports.export'],password=None))
s.login(profile['login'],profile['password'])
assert 'Запад' in s.req(query(csv=True))
s.req(query(ids=[second],csv=True),status=403)
a.req('employees/'+str(uid),dict(profile,rights=['fuel.view'],password=None))
s.login(profile['login'],profile['password'])
s.req(query(),status=403)
s.req(query(csv=True),status=403)
print('OK period boundaries, latest revision, same shift across sites, grades, payments, CSV, legacy summaries and staff access')
