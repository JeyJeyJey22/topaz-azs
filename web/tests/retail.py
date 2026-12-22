"""Local-only station and simulated 1C client."""
from pathlib import Path
import secrets
exec(Path(__file__).with_name('receive.py').read_text())
site=admin.station
def control(op,scope='test',status=200,**args):
 return admin.req('retail',dict(op=op,scope=scope,**args),status)
def sync(op='next',data=None,status=200,scope='test',station=site,key=None):
 try:
  r=urlopen(Request(url+f'/v1/retail/{station}/{scope}/{op}',json.dumps(data or {}).encode(),
    {'Accept':'application/json','Authorization':'Bearer '+(key or test),'Content-Type':'application/json'}))
 except HTTPError as e:r=e
 assert r.status==status,(r.status,status,r.read()[:150])
 with r:
  if status==200:return json.load(r)
assert not admin.req('retail')['links']
test=control('issue')['token']
sync(status=204)
sync(key=token,status=401)
sync(scope='live',status=401)
sync(station=1,status=401)
info=admin.req('retail')
assert test not in json.dumps(info) and len(info['examples'])==2
ex=next(x for x in info['examples'] if x['kind']=='bill')
control('sample',id=ex['id'])
preview=sync('preview')
assert preview['lines'][0]['barcode']=='0012345' and preview['bill']['sum']==12
ack=dict(key=preview['key'],state='done',result='test')
sync('ack',ack,409)
assert sync()==preview and sync()==preview
sync('ack',dict(ack,state='failed'),204)
sync(status=204)
control('retry',id=admin.req('retail')['links'][0]['rows'][0]['id'])
assert sync()==preview
sync('ack',ack,204)
sync('ack',ack,204)
sync('ack',dict(ack,state='failed'),409)
control('sample',id=ex['id'])
sync(status=204)
live=control('issue','live')['token']
control('sample','live',403,id=ex['id'])
sync(scope='live',key=live,status=204)
new=admin.req('intake',dict(product,barcode='00045678'))
admin.req('bills',dict(bill,number='50',topaz='383',lines=[dict(line,item=new['ext'])]))
sync(status=204)
for kind in ['product','bill']:
 job=send(status=200)
 assert job['kind']==kind
 send('/jobs/'+job['job'],dict(status='done',result='test'),'PUT')
 for scope,key in [('live',live),('test',test)]:
  msg=sync(scope=scope,key=key)
  assert msg['key']==job['job'] and msg['kind']==kind and msg['scope']==scope
  assert msg['lines'][0]['barcode']=='00045678' and msg['lines'][0]['taxKey']=='id:1'
  sync('ack',dict(ack,key=job['job']),204,scope=scope,key=key)
sync(status=204)
control('disable')
sync(status=401)
old=test
test=control('issue')['token']
sync(key=old,status=401)
sync(status=204)
rights=['shop.view','bills.view','onec.export']
role=admin.req('roles',dict(name='Обмен '+worker[:7],rights=rights))['id']
login='one'+worker[:7]
pw=secrets.token_urlsafe(16)
admin.req('employees',dict(login=login,name='1С',active=True,role_id=role,rights=rights,station_ids=[site],password=pw))
emp=Client()
emp.login(login,pw)
emp.req('retail',status=403)
emp.req('retail',dict(op='issue',scope='live'),403)
print('OK scopes, no history, samples, duplicates, replay, retries, automatic products and bills, key rotation, staff rights')
