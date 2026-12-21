"""Run from access.py with --stations PATH_TO_SYNTHETIC_CATALOG on a local fixture only."""
import json,uuid,time
from urllib.request import urlopen,Request
from urllib.error import HTTPError
from urllib.parse import quote

def check_sites(admin,staff,profile,uid,url,shop):
    assert url=='http://127.0.0.1:8785'
    primary=admin.req('dashboard')
    staff.req('audit',status=403)
    staff.req('stations',{},403)
    name='Север '+uuid.uuid4().hex[:6]
    second=admin.req('stations',dict(name=name))['id']
    admin.req('stations',dict(name=name.upper()),409)
    staff.station=second
    staff.req('dashboard',status=403)
    admin.station=second
    db=admin.req('dashboard')
    assert db['site']['id']==second and not db['site']['outbound']
    assert not any(db[k] for k in ['shifts','stock','catalog','partners','items','payments'])
    admin.req('shifts/289',status=404)
    admin.req('payments/'+str(primary['payments'][0]['id'])+'/void',{},404)
    admin.req('link',dict(worker=primary['site']['worker']),409)
    worker=uuid.uuid4().hex
    token=admin.req('link',dict(worker=worker))['token']
    def send(path,method,payload,status=204,headers=None,station=worker):
        try:
            r=urlopen(Request(url+'/v1/stations/'+station+path,json.dumps(payload).encode(),
                {'Accept':'application/json','Authorization':'Bearer '+token,'Content-Type':'application/json',**(headers or {})},method=method))
        except HTTPError as e:r=e
        assert r.status==status,(path,r.status,r.read()[:100])
        if status==200:return json.load(r)
    admin.station=1
    body=admin.req('shifts/10001')
    admin.station=second
    body['stationId']=worker
    body['data']['shift']['number']=42
    headers={'X-Shift-Revision':'1','Idempotency-Key':worker+'-10001-1'}
    send('/shifts/10001','PUT',body,headers=headers)
    send('/jobs','POST',{},401,station=primary['site']['worker'])
    send('/jobs','POST',{})
    catalog=json.load(open(shop))
    catalog['stationId']=worker
    send('/catalog','PUT',catalog,headers={'X-Catalog-Revision':'1','Idempotency-Key':worker+'-catalog-1'})
    data=admin.req('dashboard')
    assert len(data['shifts'])==1 and data['shifts'][0]['number']==42
    assert data['catalog']['items'][0]['prices'][0]['price']==4275
    admin.req('partner',dict(pid=998,name='Юг',opening=800))
    admin.req('employees/'+str(uid),dict(profile,station_ids=[99999999]),422)
    admin.req('employees/'+str(uid),dict(profile,station_ids=[second],password=None,
        rights=['shop.view','items.edit','partners.view','payments.add','audit.view']))
    staff.login(profile['login'],profile['password'])
    assert [s['id'] for s in staff.req('dashboard')['sites']]==[second]
    staff.req('audit?scope=all',status=403)
    staff.req('audit?station=1',status=403)
    staff.req('audit?scope=access',status=403)
    staff.station=1
    for target in ['audit','dashboard','shifts/289']:staff.req(target,status=403)
    staff.req('payment',{},403)
    staff.station=None
    item=dict(item=1,name='Бензин',price=1500,codes=['000001','1234'],unit='л')
    staff.req('item',item)
    changed=dict(item,price=2200)
    staff.req('item',changed)
    staff.req('item',changed)
    payment=dict(pid=998,amount=123,paid='2026-12-01',request_id=primary['payments'][0]['request_id'])
    staff.req('payment',payment)
    staff.req('payment',payment)
    journal=staff.req('audit?actor='+str(uid))
    assert journal['total']==3 and all(r['station_id']==second for r in journal['rows'])
    assert journal['rows'][1]['changes']==[dict(field='Цена',old='15,00 ₽',new='22,00 ₽')]
    assert staff.req('audit?q='+quote('БЕНЗИН'))['total']==2
    assert staff.req('audit?from='+str(int(time.time())+3600))['total']==0
    assert staff.req('audit?area=payments')['total']==1
    admin.req('outbound',dict(enabled=True))
    admin.req('item',dict(item=500,name='Вода',unit='шт.',codes=['00012'],price_type=1,price=4900,auto=True))
    job=send('/jobs','POST',{},200)
    assert job['station']==worker and job['body']['expected']==4275
    send('/jobs/'+job['job'],'PUT',dict(status='failed',result='test'))
    admin.station=1
    admin.req('jobs/'+job['job']+'/retry',{},409)
    for k in ['stock','catalog','shifts','payments','items','partners']:assert primary[k]==admin.req('dashboard')[k],k
    admin.station=second
    admin.req('jobs/'+job['job']+'/retry',{})
    assert send('/jobs','POST',{},200)['job']==job['job']
    admin.req('outbound',dict(enabled=False))
    bill=dict(number='45',topaz='381',date='2026-12-01',supplier='Тест',partner='12',storage='2',priceType='1',within=True,
        lines=[dict(name='Вода',item='500',unit='1',nds='0',qty='1',factor='1',price='10.00',total='10.00')])
    admin.req('bills',bill)
    bid=admin.req('bills')[0]['id']
    admin.station=1
    assert bid not in [b['id'] for b in admin.req('bills')]
    admin.req('bills/'+str(bid)+'/xml',{},404)
    entries=admin.req('audit?scope=all')
    assert entries['total']>25 and len(entries['rows'])==25
    events=[]
    for page in range(1,(entries['total']+24)//25+1):
        events+=admin.req('audit?scope=all&page='+str(page))['rows']
    assert len(set(r['id'] for r in events))==entries['total']
    assert token not in str(events) and profile['password'] not in str(events) and 'password_hash' not in str(events)
    assert any(r['area']=='access' for r in events) and any(r['area']=='stock' for r in events)
    print('OK separate stations, identical IDs, worker auth, queues, access, journal, filters, pagination, secrets')
