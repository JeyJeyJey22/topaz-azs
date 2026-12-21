"""Generate read-only checks for the station that supplied shift 289."""
from pathlib import Path
import hashlib, re, sqlite3, zipfile
from parse import col, tabs
root = Path(__file__).resolve().parent
original = (root/'Shift.sql').read_text('ascii')
start = original.split('WITH picked')[0]
scope = '''WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."RegFault"
  FROM "sysSessions" s
  WHERE s."Deleted" = 0 AND s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP
    AND EXISTS (SELECT 1 FROM "trFastTradeH" z WHERE z."SessionID" = s."SessionID")
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
'''
queries = ['''SELECT s."SessionID" AS CHECK_SESSION_ID, s."SessionNum" AS SHIFT_NUMBER,
       s."StartDateTime" AS SHIFT_START, s."EndDateTime" AS SHIFT_END
FROM "sysSessions" s WHERE s."SessionID" = 289 AND s."SessionNum" = 289''',
'''SELECT o."PaymentModeID" AS PAY_CODE, m."Name" AS PAY_NAME, o."StatusOrder" AS FUEL_STATUS,
       o."TankID" AS TANK_ID, o."Price" AS ORDER_PRICE, o."PricePump" AS PUMP_PRICE,
       COUNT(*) AS ORDER_COUNT, SUM(o."VolumeOrdered") AS REQUESTED,
       SUM(o."Volume") AS RECORDED, SUM(o."Amount") AS ORDER_AMOUNT,
       SUM(o."AmountCash") AS CASH_AMOUNT, SUM(o."AmountCashless") AS NONCASH_AMOUNT,
       SUM(CASE WHEN o."VolumeOrdered" <> o."Volume" THEN 1 ELSE 0 END) AS VOL_DIFF_COUNT,
       SUM(CASE WHEN o."Amount" <> o."AmountCash" + o."AmountCashless" THEN 1 ELSE 0 END) AS PAY_DIFF_COUNT
FROM "flOrders" o LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID" = o."PaymentModeID"
WHERE o."SessionID" = 289
GROUP BY o."PaymentModeID", m."Name", o."StatusOrder", o."TankID", o."Price", o."PricePump"
ORDER BY 1,4''',
'''SELECT c."DocTypeID" AS CASH_DOC_TYPE, y."Name" AS DOC_KIND, c."CashID" AS CASH_ID,
       COUNT(*) AS ENTRY_COUNT, SUM(c."Amount") AS REGISTER_AMOUNT
FROM "rgCashes" c LEFT JOIN "sysDocTypes" y ON y."DocTypeID" = c."DocTypeID"
WHERE c."SessionID" = 289
GROUP BY c."DocTypeID", y."Name", c."CashID"''',
'''SELECT t."TankID" AS TANK_ID_289, t."TankNum" AS SHIFT_TANK_NUMBER,
       t."IsAccessible" AS SHIFT_ACCESS, a."IsVisibleInPanel" AS VISIBLE_NOW,
       a."Deleted" AS DELETED_NOW
FROM "flSesTanks" t LEFT JOIN "dcTanks" a ON a."TankID" = t."TankID"
WHERE t."SessionID" = 289 ORDER BY t."TankNum"''',
'''SELECT COUNT(*) AS SHOP_HEADERS_289 FROM "trFastTradeH" h WHERE h."SessionID" = 289''',
scope+'''SELECT p."SessionID" AS SHOP_SESSION_ID, p."SessionNum" AS SHOP_SHIFT_NUMBER,
       p."StartDateTime" AS SHOP_START, p."EndDateTime" AS SHOP_END,
       p."RegFault" AS SHOP_FAULT_FLAG FROM picked p''']
for block in original.split('WITH picked AS (')[1:]:
 if 'SHOP_' in block:
  q='SELECT h.'+block.split('SELECT h.',1)[1].split(';',1)[0]
  q=q.replace('AS PAY_MODE,','AS PAY_MODE, m."Name" AS PAY_NAME,').replace('LEFT JOIN "dcBooleans"', 'LEFT JOIN "dcPaymentModes" m ON m."PaymentModeID" = h."PaymentModeID"\nLEFT JOIN "dcBooleans"')
  queries.append(scope+q+', m."Name"')
assert len(queries)==8
sql=start+';\n\n'.join(queries)+""";

SELECT 'DETAIL_COMPLETE' AS EXPORT_STATUS FROM RDB$DATABASE;
ROLLBACK;
QUIT;
"""
assert 'READ ONLY' in sql and not re.search(r'\b(UPDATE|DELETE|INSERT|EXECUTE|ALTER|DROP|CREATE|MERGE|GRANT|COMMIT)\b',sql,re.I)
db=sqlite3.connect(':memory:')
db.row_factory=sqlite3.Row
for t in tabs:
 db.execute('CREATE TABLE "'+t+'" ('+', '.join('"'+n+'"' for n in col(t))+')')
def check(q):
 links=dict((a,t) for t,a in re.findall(r'(?:FROM|JOIN) "([^"]+)" (\w+)',q))
 links['p']='sysSessions'
 for a,n in re.findall(r'(\w+)\."([^"]+)"',q):
  assert n in col(links[a]),(a,n)
 q=q.replace('SELECT FIRST 1','SELECT').replace('DESC\n)','DESC LIMIT 1\n)')
 return [dict(r) for r in db.execute(q)]
db.executescript("""
INSERT INTO sysSessions(SessionID,SessionNum,StartDateTime,EndDateTime,Deleted) VALUES
(288,288,'2025-01-01','2025-01-02',0),(289,289,'2025-01-02','2025-01-03',0),(290,290,'2025-01-03',NULL,0);
INSERT INTO dcPaymentModes(PaymentModeID, Name) VALUES(101,'test');
INSERT INTO flOrders(SessionID,PaymentModeID,TankID,VolumeOrdered,Volume,Amount,AmountCash,AmountCashless) VALUES
(289,101,237,0,24.99,1996.70,0,0);
""")
assert not any(check(q) for q in queries[5:])
db.executescript("""
INSERT INTO trFastTradeH(SessionID,FastTradeHID,PaymentModeID,AmountCash) VALUES (288,1,101,10),(290,2,101,55);
INSERT INTO trFastTradeD(FastTradeHID,Total) VALUES (1,4),(1,6),(2,55);
PRAGMA query_only=ON;
""")
s,f,c,t,n,sh,h,d=map(check,queries)
assert s[0]['CHECK_SESSION_ID']==289 and f[0]['PAY_NAME']=='test' and f[0]['PAY_DIFF_COUNT']==1 and f[0]['VOL_DIFF_COUNT']==1
assert n[0]['SHOP_HEADERS_289']==0 and sh[0]['SHOP_SESSION_ID']==288 and h[0]['HEADER_CASH']==10 and d[0]['LINE_TOTAL']==10
file=root/'Detail289.sql'
file.write_bytes(sql.replace('\n','\r\n').encode('ascii'))
launch=(root/'launch.template').read_text().split('После завершения')[0].replace('Shift.sql','Detail289.sql').replace('shift-check-', 'detail-289-').replace('SHIFT_CHECK_COMPLETE','DETAIL_COMPLETE').replace('PICKED_SESSION_ID','CHECK_SESSION_ID').replace('Сверка одной закрытой смены ТОПАЗ-АЗС','ТОПАЗ-АЗС • Проверка оплат смены 289 и последней закрытой смены с документами магазина').replace('SQLHASH',hashlib.sha256(file.read_bytes()).hexdigest().upper())
launch+='''Проверьте, что SHIFT_NUMBER равен 289 и дата смены 21.12.2026.
SHOP_SHIFT_NUMBER может отличаться. Если магазин не найден, этого поля не будет.
Поля VISIBLE_NOW и DELETED_NOW показывают текущую настройку резервуара.
Выходной файл detail-289-*.txt содержит названия способов оплаты и суммы.
Просмотрите его перед передачей. Не передавайте пароль, файл базы или параметры подключения.
'''
with zipfile.ZipFile(root/'Topaz-Detail289.zip','w',zipfile.ZIP_DEFLATED) as z:
 z.write(file,file.name)
 z.writestr('Start.txt',launch.replace('\n','\r\n').encode('utf-8-sig'))
with zipfile.ZipFile(root/'Topaz-Detail289.zip') as z:
 assert not z.testzip() and hashlib.sha256(z.read('Detail289.sql')).hexdigest().upper() in z.read('Start.txt').decode('utf-8-sig')
print('OK')
