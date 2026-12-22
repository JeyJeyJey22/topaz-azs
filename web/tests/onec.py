"""Run after tests/receive.py and tests/onec.mjs on an isolated local cabinet."""
from cabinet_client import Client, user, password
import secrets, uuid, sys
from pathlib import Path
from openpyxl import load_workbook

folder=Path(sys.argv[1]).parent
cards=load_workbook(folder/'products.xlsx').active
book=load_workbook(folder/'lines.xlsx')
assert [x.value for x in cards[1]]==['Наименование','Штрихкод','Единица измерения','Группа','Вид номенклатуры','Ставка НДС']
for cell in ['E2','F2']:
 assert not cards[cell].value and cards[cell].fill.fgColor.rgb.endswith('FFF2CC')
assert cards['B2'].value=='0012345' and cards['B2'].data_type=='s'
assert book.active['A2'].value=='0012345' and book.active['B2'].value==1.5
assert book.active['C2'].value==8 and book.active['E2'].value==12 and book['Сверка']['B9'].value==12
print('OK XLSX text barcode, numbers, purchase price, check total')

a=Client()
a.req('onec',status=401)
a.login(user,password)
site=next(s['id'] for s in reversed(a.req('dashboard')['sites']) if s['name'].startswith('Приёмка '))
a.station=site
doc=next(b for b in a.req('bills') if b['number']=='48')
url='onec/'+str(doc['id'])
data=a.req(url)
assert data['previous'] and data['products'][0]['barcode']=='0012345'
payload=dict(kind='bill',version=data['version'],previous=data['previous'])
a.req(url,dict(payload,version='x'*64),409)
a.req(url,dict(payload,previous=None),409)
assert a.req(url,payload)['previous']!=payload['previous']
a.req(url,payload,409)
assert next(b for b in a.req('bills') if b['number']=='48')==doc and doc['delivery']=='done'
assert 'для 1С' in a.req('audit?area=bills')['rows'][0]['action']
a.station=1
a.req(url,status=404)
a.req(url,payload,404)
suffix=uuid.uuid4().hex[:8]
rights=['shop.view','bills.view']
role=a.req('roles',dict(name='Учёт '+suffix,rights=rights))['id']
profile=dict(login='onec'+suffix,name='1С',active=True,role_id=role,rights=rights,station_ids=[site],password=secrets.token_urlsafe(16))
uid=a.req('employees',profile)['id']
staff=Client()
staff.login(profile['login'],profile['password'])
staff.req(url,status=403)
staff.req('onec',payload,403)
a.req('employees/'+str(uid),dict(profile,rights=rights+['onec.export'],password=None))
staff.login(profile['login'],profile['password'])
assert staff.req(url)['station']==site
staff.station=1
staff.req('onec',status=403)
print('OK restricted role, site, stale revision, repeat, audit and TOPAZ delivery')

# First fixture site has a shared barcode on product 501 and an item without codes.
def check(items,ok=False):
 n=str(secrets.randbelow(90000000)+10000000)
 lines=[dict(name='Тест',item=key,unit='@base',nds='@base',qty='1.125',factor=factor,price='8.00',total='9.00') for key,factor in items]
 a.req('bills',dict(number=n,date='2026-12-01',supplier='Тест',partner='12',storage='2',priceType='1',within=True,auto=False,lines=lines))
 path='onec/'+str(a.req('bills')[0]['id'])
 data=a.req(path)
 if ok:
  assert not data['issues'] and len(data['products'])==1 and len(data['lines'])==2
  assert data['products'][0]['barcode']=='00012' and data['lines'][0]['amount']=='9.00'
 else:
  assert len(data['issues'])==len(items),data
  a.req(path,dict(kind='bill',version=data['version']),409)
check([('@id:501','1'),('@id:502','1'),('missing','1'),('@id:500','6')])
check([('@id:500','1'),('@id:500','1')],True)
print('OK conflicting, missing and unknown codes, packaging, unique products and duplicate lines')
