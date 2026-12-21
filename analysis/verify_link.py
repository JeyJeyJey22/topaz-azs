from parse import tabs,col
from pathlib import Path
import sqlite3, re, hashlib, zipfile
base=Path(__file__).resolve().parent
f=base/'Link289.sql'
source=f.read_text()
assert 'READ ONLY' in source and 'ROLLBACK;' in source
assert not re.search(r'\b(UPDATE|DELETE|INSERT|EXECUTE|ALTER|DROP|CREATE|MERGE|GRANT|COMMIT)\b',source,re.I)
db=sqlite3.connect(':memory:')
db.row_factory=sqlite3.Row
for t in tabs:db.execute('CREATE TABLE "'+t+'" ('+', '.join('"'+n+'"' for n in col(t))+')')
db.executescript("""
INSERT INTO sysSessions (SessionID,SessionNum) VALUES (250,250),(289,289);
INSERT INTO flOrders(OrderID,SessionID,PaymentModeID,Amount,AmountCash,AmountCashless) VALUES
 (1,289,104,999.7,1000,0),(2,289,103,699,0,699);
INSERT INTO rgCashes(SessionID,DocID,CashID,DocTypeID,Amount) VALUES
 (289,1,3,6,1000),(289,1,3,6,-0.30),(289,1,3,8,90),(289,9,3,6,5),(250,6,3,10,275);
INSERT INTO trFastTradeH(SessionID,FastTradeHID,StorageID) VALUES(250,6,2);
INSERT INTO trFastTradeD(FastTradeHID,FastTradeDID,ItemID,Total) VALUES(6,7,5,120),(6,8,5,155);
INSERT INTO rgItemRests(DocID,DocPositionID,StorageID,ItemID,Quantity,DocTypeID) VALUES
 (6,7,2,5,-1,10),(6,8,2,5,-1,10);
PRAGMA query_only=ON;
""")
data=[]
for q in re.sub(r'--.*','',source).split(';'):
 q=q.strip()
 if not q.startswith(('SELECT','WITH')) or 'RDB$DATABASE' in q:continue
 links={a:t for t,a in re.findall(r'(?:FROM|JOIN) "([^"]+)" (\w+)',q)}
 for a,n in re.findall(r'(\w+)\."([^"]+)"',q):
  assert n in col(links[a]),(a,n)
 data.append([dict(r) for r in db.execute(q)])
s,p,c,d,h,n,r=data
assert len(s)==2 and len(p)==2 and p[0]['MATCHED_COUNT']==0 and p[1]['EXACT_COUNT']==1 and p[1]['ENTRY_COUNT']==2
assert c[0]['UNMATCHED_REGISTER_ROWS']==1 and len(d)==1 and h[0]['SHOP_TOTAL']==275
assert n[0]['CASH_ROWS_250']==1 and r[0]['MATCHED_LINES']==2 and r[0]['STOCK_ROWS']==2
text=(base/'launch.template').read_text().split('После завершения')[0].replace('Сверка одной закрытой смены ТОПАЗ-АЗС','Проверка связей документов ТОПАЗ-АЗС за смены 289 и 250').replace('Shift.sql','Link289.sql').replace('SQLHASH',hashlib.sha256(f.read_bytes()).hexdigest().upper()).replace('shift-check-', 'link-289-').replace('SHIFT_CHECK_COMPLETE','LINK_CHECK_COMPLETE').replace('PICKED_SESSION_ID','CHECK_SESSION_ID')
text+='Проверьте номера смен 250 и 289. Файл link-289-*.txt содержит суммы, объёмы и коды операций с расхождениями. Перед передачей просмотрите его. Пароли и база не нужны.'
with zipfile.ZipFile(base/'Topaz-Link289.zip','w',zipfile.ZIP_DEFLATED) as z:
 z.write(f,f.name)
 z.writestr('Start.txt',text.replace('\n','\r\n').encode('utf-8-sig'))
with zipfile.ZipFile(base/'Topaz-Link289.zip') as z:
 assert not z.testzip() and hashlib.sha256(z.read('Link289.sql')).hexdigest().upper() in z.read('Start.txt').decode('utf-8-sig')
print('OK')
