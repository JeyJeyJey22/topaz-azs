"""Shared client for isolated local integration tests."""
import json,re,sys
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
  if status!=200:
   r.close()
   return
  if r.headers.get_content_type()=='text/csv':return r.read().decode('utf-8-sig')
  data=json.load(r)
  if type(data)==dict and 'csrf' in data:self.csrf=data['csrf']
  return data
 def login(self,name,pw,status=200): self.req('login',dict(user=name,password=pw),status)
