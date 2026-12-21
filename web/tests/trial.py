"""One-shot trial against the authenticated cabinet. Never link a station or call the stock API."""
from pathlib import Path
import subprocess,hashlib
exec(Path('tests/smoke.py').read_text().split("if '--fixture'")[0])
before=req('/api/dashboard')
assert req('/api/catalog-trial')['result'] is None
issue=lambda:req('/api/catalog-trial',{})['code']
if '--demo' in sys.argv:
 code=issue()
 subprocess.run(['dotnet','../worker/bin/Release/net10.0/StationWorker.dll','test-demo'],input=code+'\n',text=True,check=True)
 info=req('/api/catalog-trial')['result']
 assert info['demo'] and (info['items'],info['codes'],info['prices'],info['rests'],info['changes'])==(2,3,2,2,1)
else:
 payload=json.load(open(sys.argv[2]))
 def send(code,data,status):
  return req('/v1/catalog-trial',data,status,'PUT',{'Authorization':'Bearer '+code})
 prior=issue()
 code=issue()
 send(prior,payload,401)
 send(code,{},422)
 assert req('/api/catalog-trial')['waiting']
 result=send(code,payload,200)
 assert result['trial'] and result['digest']==hashlib.sha256(json.dumps(payload,ensure_ascii=False).encode()).hexdigest()
 send(code,payload,401)
 info=req('/api/catalog-trial')['result']
 assert info==result['result'] and info['items']==3 and info['codes']==3 and info['prices']==2
 assert info['duplicates']==1 and info['noPrice']==2 and info['rests']==2 and info['changes']==1
 assert 'Вода' not in str(info)
assert not req('/api/catalog-trial')['waiting']
assert req('/api/dashboard')==before
print('Trial accepted, summary checked, operational dashboard unchanged')
req('/logout',{})
