"""Integration suite for an isolated local cabinet with tests/fixture.py loaded."""
import json,re,sys,uuid,secrets
from urllib.request import build_opener,Request,HTTPCookieProcessor
from urllib.error import HTTPError
url,user,password=open(sys.argv[1]).read().splitlines()[:3]
assert url=='http://127.0.0.1:8785' and '--fixture' in sys.argv
class Client:
 def __init__(self):
  self.station=None
  self.client=build_opener(HTTPCookieProcessor())
  self.csrf=re.search('name="csrf-token" content="(.*?)"',self.client.open(url+'/').read().decode())[1]
 def req(self,path,body=None,status=200):
  try:
   r=self.client.open(Request(url+'/api/'+path if path!='login' else url+'/login',None if body is None else json.dumps(body).encode(),{'Accept':'application/json','Content-Type':'application/json','X-CSRF-TOKEN':self.csrf,**({'X-Station-Id':str(self.station)} if self.station else {})}),timeout=10)
  except HTTPError as e:r=e
  assert r.status==status,(path,r.status,status,r.read()[:150])
  if status!=200:return
  if r.headers.get_content_type()=='text/csv':return r.read().decode('utf-8-sig')
  data=json.load(r)
  if type(data)==dict and 'csrf' in data:self.csrf=data['csrf']
  return data
 def login(self,name,pw,status=200): self.req('login',dict(user=name,password=pw),status)
a=Client()
a.req('access',status=401)
a.login(user,password)
assert a.req('dashboard')['me']['owner']
assert 'Сумма' in a.req('shifts/289/csv')
meta=a.req('access')
assert len(meta['roles'])>=4
suffix=uuid.uuid4().hex[:8]
role=dict(name='Касса '+suffix,rights=['shop.view'])
rid=a.req('roles',role)['id']
a.req('roles',role,409)
a.req('roles',dict(role,rights=['owner']),422)
a.req('roles',dict(role,rights=['payments.void']),422)
staff=dict(login='user'+suffix,name='Тест',password=secrets.token_urlsafe(16),active=True,role_id=rid,rights=['shop.view','stock.edit'])
a.req('employees',dict(staff,login=user),409)
uid=a.req('employees',staff)['id']
a.req('roles/%s/remove'%rid,{},409)
assert 'password' not in str(a.req('access')['employees'])
s=Client()
s.login(staff['login'],staff['password'])
info=s.req('dashboard')
assert not info['partners'] and not info['charges'] and not info['payments'] and not info['review']
assert 'worker' not in info['site'] and 'jobs' not in info['site']
assert info['items'] and info['shifts'] and 'groups' not in info['shifts'][0]
assert set(s.req('shifts/10001')['data'])=={'shop','lines'}
assert sorted(info['me']['rights'])==['shop.view','stock.edit']
for endpoint in ['access','bills','catalog-trial','shifts/289/csv']:s.req(endpoint,status=403)
for endpoint in ['employees','roles','employees/'+str(uid),'roles/'+str(rid),'roles/%s/remove'%rid,'station','link','outbound','jobs/'+str(uuid.uuid4())+'/retry','catalog-trial','payment','partner','payments/1/void','item','bills','bills/1/xml']:s.req(endpoint,{},403)
s.req('stock',dict(kind='receipt',warehouse=2,item=1,date='2026-12-01',reference='test',qty=900,request_id=str(uuid.uuid4())))
print('OK owner, extra right, protected endpoints, limited dashboard and shift details')
a.req('roles/'+str(rid),dict(role,rights=['shop.view','items.edit','partners.view']))
s.req('dashboard',status=401)
s.login(staff['login'],staff['password'])
assert set(s.req('dashboard')['me']['rights'])=={'shop.view','items.edit','partners.view','stock.edit'}
updated=dict(staff,rights=['partners.view','payments.add'],password=None)
a.req('employees/'+str(uid),updated)
s.req('dashboard',status=401)
s.login(staff['login'],staff['password'])
info=s.req('dashboard')
assert info['partners'] and not info['items'] and not info['catalog'] and not info['shifts']
s.req('shifts/10001',status=403)
s.req('payments/1/void',{},403)
s.req('payment',dict(pid=998,amount=10,paid='2026-12-01',request_id=str(uuid.uuid4())))
other=Client()
other.login(staff['login'],staff['password'])
pw=secrets.token_urlsafe(15)
s.req('password',dict(current=staff['password'],password=pw))
other.req('dashboard',status=401)
assert s.req('dashboard')['me']['id']==uid
a.req('employees/'+str(uid),dict(updated,active=False))
s.req('dashboard',status=401)
s.login(staff['login'],pw,401)
a.req('employees/'+str(uid),dict(updated,rights=['fuel.view'],password=staff['password']))
s.login(staff['login'],staff['password'])
assert set(s.req('shifts/10001')['data'])=={'fuel'}
fuel_row=s.req('shifts/10001')['data']['fuel'][0]
assert 'agentPartnerId' not in fuel_row and fuel_row['status']==0
assert 'shop' not in s.req('dashboard')['shifts'][0]
extra=a.req('roles',dict(role,name='Удаляемая '+suffix))['id']
a.req('roles/%s/remove'%extra,{})
print('OK inheritance, overrides, session revocation, password change, blocking, reset, role deletion')

a.req('employees/'+str(uid),dict(updated,rights=['reports.view','reports.export']))
s.login(staff['login'],staff['password'])
assert 'Сумма' in s.req('shifts/289/csv')
s.req('shifts/289',status=403)
assert not s.req('dashboard')['catalog']
print('OK permitted CSV with no access to raw shifts')
if '--outbound' in sys.argv:
 import sqlite3,pathlib
 path=pathlib.Path(sys.argv[1]).resolve().parent
 assert path.name.startswith('azs-roles.') and path.parent in (pathlib.Path('/tmp'),pathlib.Path('/private/tmp'))
 with sqlite3.connect(path/'test.sqlite') as conn:
  assert conn.execute("select login from employees where id=?",(uid,)).fetchone()[0]==staff['login']
  conn.execute('update stations set outbound=1 where id=1')
 try:
  write=['shop.view','items.edit','bills.view','bills.create']
  a.req('employees/'+str(uid),dict(updated,rights=write))
  s.login(staff['login'],staff['password'])
  item=dict(item=500,name='Вода',unit='шт.',codes=['00012'],price_type=1,price=4900,auto=True)
  bill=dict(number=suffix,topaz='381',date='2026-12-01',supplier='Тест',partner='12',storage='2',priceType='1',within=True,auto=True,
   lines=[dict(name='Вода',item='500',unit='1',nds='0',qty='1',factor='1',price='10.00',total='10.00')])
  s.req('item',item,403)
  s.req('bills',bill,403)
  a.req('employees/'+str(uid),dict(updated,rights=write+['topaz.send']))
  s.login(staff['login'],staff['password'])
  s.req('item',item)
  s.req('bills',bill)
  s.req('outbound',dict(enabled=False),403)
  assert len(a.req('dashboard')['site']['jobs'])==2
  print('OK separate permission for outbound bills and prices')
 finally:
  with conn:conn.execute('update stations set outbound=0 where id=1')

if '--stations' in sys.argv:
 from stations import check_sites
 check_sites(a,s,staff,uid,url,sys.argv[sys.argv.index('--stations')+1])
