from build import *
import sqlite3
db=sqlite3.connect(':memory:')
db.row_factory=sqlite3.Row
assert not re.search(r'\b(UPDATE|DELETE|INSERT|EXECUTE|ALTER|DROP|CREATE|MERGE|GRANT|COMMIT)\b',sql,re.I)
assert 'READ ONLY' in sql and 'ROLLBACK;' in sql and 'SHIFT_CHECK_COMPLETE' in sql
for t in tabs:
 db.execute('CREATE TABLE "'+t+'" ('+', '.join('"'+n+'"' for n in col(t))+')')
def addrow(t, **vals):
 db.execute('INSERT INTO "'+t+'" ('+', '.join('"'+n+'"' for n in vals)+') VALUES ('+', '.join('?'*len(vals))+')',list(vals.values()))
def check(q):
 links=dict((a,t) for t,a in re.findall(r'(?:FROM|JOIN) "([^"]+)" (\w+)',q))
 links['p']='sysSessions'
 for a,n in re.findall(r'(\w+)\."([^"]+)"',q):
  assert n in col(links[a]),(a,n)
 assert 'SessionID' in q and q.startswith(scope)
 # SQLite fixture changes only the Firebird-specific FIRST 1 syntax.
 q=q.replace('SELECT FIRST 1','SELECT').replace('DESC\n)','DESC LIMIT 1\n)')
 return [dict(r) for r in db.execute(q)]
assert all(check(q)==[] for q in queries)
for k,end,deleted in [(1,2,0),(2,3,0),(3,None,0),(4,5,1)]:
 addrow('sysSessions',SessionID=k,SessionNum=k,StartDateTime='2025-01-0'+str(k), EndDateTime='2025-01-0'+str(end) if end else None,Deleted=deleted)
 addrow('flOrders',SessionID=k,FuelID=3,TankID=1,VolumeOrdered=50,Volume=47,StatusOrder=10,Amount=3290)
addrow('flOrders',SessionID=2,FuelID=3,TankID=2,VolumeOrdered=5,Volume=5,StatusOrder=10,Amount=350)
addrow('flOrders',SessionID=2,FuelID=3,TankID=1,VolumeOrdered=100,Volume=0,StatusOrder=11,Amount=0)
addrow('flSesTanks',SessionID=2,TankID=1,FactFuelVolume=None)
addrow('flRecepts',SessionID=2,TankID=1,DocVolume=55,Discrepancy=-1)
addrow('flTechReturns',SessionID=2,TankID=1,Volume=2)
addrow('rgFuels',SessionID=2,TankID=1,Volume=-47)
addrow('trFastTradeH',SessionID=2,FastTradeHID=111,AmountCash=600,IsReturn=0)
addrow('trFastTradeH',SessionID=2,FastTradeHID=112,AmountCash=120,IsReturn=1)
for k,price in [(111,200),(111,400),(112,120)]:
 addrow('trFastTradeD',FastTradeHID=k,Total=price)
db.execute('PRAGMA query_only=ON')
s,o,t,r,a,f,h,d=map(check,queries)
assert s[0]['PICKED_SESSION_ID']==2 and len(o)==3
assert sorted((i['VOL_ORDERED'],i['VOL_RECORDED']) for i in o)==[(5,5),(50,47),(100,0)]
assert t[0]['FACT_VOLUME'] is None and r[0]['RECEIPT_DIFF']==-1 and a[0]['TECH_RETURN_VOLUME']==2 and f[0]['REGISTER_VOLUME']==-47
assert sorted(i['HEADER_CASH'] for i in h)==[120,600] and sorted((i['LINE_COUNT'],i['LINE_TOTAL'],i['CHECKS_WITH_LINES']) for i in d)==[(1,120,1),(2,600,1)]
print('PASS: case-sensitive names, empty DB, open/deleted shifts, split tanks, status groups, volumes, returns, multi-line basket and nullable measurements')
