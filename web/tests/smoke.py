from urllib.request import build_opener,Request,HTTPCookieProcessor
from urllib.error import HTTPError
import re, json,sys,uuid
url,user,password=open(sys.argv[1]).read().splitlines()[:3]
client=build_opener(HTTPCookieProcessor())
def req(path, data=None, status=200,verb=None,more={}):
 headers={'Accept':'application/json','Content-Type':'application/json','X-CSRF-TOKEN':csrf,**more}
 try:
  r=client.open(Request(url+path,json.dumps(data,ensure_ascii=False).encode() if data!=None else None,headers,method=verb),timeout=15)
 except HTTPError as e:r=e
 assert r.status==status,(path,r.status,r.read()[:180])
 return (json.loads(r.read()) if status==200 else r.headers)
csrf=re.search('name="csrf-token" content="(.*?)"',client.open(url+'/').read().decode())[1]
req('/api/dashboard',status=401)
csrf=req('/login',dict(user=user,password=password))['csrf']
db=req('/api/dashboard')
print('login ok',len(db['shifts']),[s['number'] for s in db['shifts']][:3])
assert any(s['number']==289 and sum(x['amount'] for x in s['groups'])==6169537 for s in db['shifts'])
if '--fixture' in sys.argv:
 exec(open('tests/fixture.py').read())
req('/logout',{})
req('/api/dashboard',status=401)
print('logout ok')
