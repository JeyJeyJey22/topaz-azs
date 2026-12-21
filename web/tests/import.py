"""Build two clearly marked aggregate-only records from the owner's reports."""
import re, json,sys
from decimal import Decimal
from pathlib import Path
src=Path(sys.argv[1]) if len(sys.argv)>1 else Path.home()/'Downloads'
def load(name,mark):
 parts=[dict(line.strip().split(None,1) for line in block.splitlines()) for block in re.split(r'\n\s*\n',(src/name).read_text('utf-8-sig').strip())]
 assert parts[-1]['EXPORT_STATUS']==mark
 return parts
a=load('shift-check.txt','SHIFT_CHECK_COMPLETE')
b=load('detail289.txt','DETAIL_COMPLETE')
assert a[0]['PICKED_SESSION_ID']==b[0]['CHECK_SESSION_ID']=='289'
def make(s,p,id):
 return dict(data=dict(shift=dict(id=id,number=id,start=s[p+'START'].replace(' ','T'),end=s[p+'END'].replace(' ','T'),deleted=0,fault=int(s.get(p+'FAULT_FLAG',s.get('FAULT_FLAG')))),tanks=[],receipts=[],fuel=[],lines=[],shop=[]),fuelGroups=[],byTank=[],shopSummary=dict(count=0,lines=0,total=0),warnings=[],summaryOnly=True)
one=make(a[0],'SHIFT_',289)
for r in a:
 if 'SHIFT_TANK_ID' in r:
  one['data']['tanks'].append(dict(id=int(r['SHIFT_TANK_ID']),number=int(r['TANK_NUM']),fuel=r['FUEL_NAME'],start=float(r['START_VOLUME']),pumped=float(r['PUMP_VOLUME']),measured=None,received=0,inDuct=0,outDuct=0,loss=0,surplus=0))
orders=[r for r in b if 'PAY_CODE'in r]
for k,field,key in [('PAY_CODE','fuelGroups','mode'),('TANK_ID','byTank','tankId')]:
 for code in sorted({i[k] for i in orders}):
  rows=[r for r in orders if r[k]==code]
  record={key:int(code),'count':sum(int(r['ORDER_COUNT']) for r in rows),'amount':sum(int(Decimal(r['ORDER_AMOUNT'])*100) for r in rows),'volume':sum(int(Decimal(r['RECORDED'])*100) for r in rows)}
  if k=='PAY_CODE':record['name']=rows[0]['PAY_NAME']
  one[field].append(record)
  if code=='105':one.update(unassigned=record['amount'],unassignedCount=record['count'])
assert sum(i['amount'] for i in one['fuelGroups'])==6169537
info=next(i for i in b if i.get('SHOP_SESSION_ID')=='250')
two=make(info,'SHOP_',250)
two['shopSummary']={'count':1,'lines':2,'total':27500,'status':-1,'storage':2,'mode':103,'name':'Картой'}
assert next(r for r in b if 'LINE_TOTAL' in r)['LINE_TOTAL']=='275.00'
two['warnings']=['check_shop_status']
two['fuelUnknown']=True
print(json.dumps([one,two],ensure_ascii=False))
