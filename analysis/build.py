from parse import *
import zipfile,hashlib
root=Path(__file__).resolve().parent
for t,fields in tabs.items():
 assert sorted(set(int(r['ORDINAL_NO']) for r in fields))==[int(r['ORDINAL_NO']) for r in fields] and len(set(col(t)))==len(fields)
for k,kk in keys.items():
 for r in kk:
  assert r['KEY_COLUMN'] in col(k)
  if r['REF_TABLE']!='<null>':assert r['REF_TABLE'] in tabs and r['REF_COLUMN'] in col(r['REF_TABLE'])
assert all(t in tabs for t in trigs)
def typ(r):
 n=r['TYPE_ID']
 if r['NUM_SCALE'] not in ['0','<null>']:return 'NUMERIC(?, '+str(-int(r['NUM_SCALE']))+')'
 return {'7':'SMALLINT','8':'INTEGER','16':'BIGINT','37':'VARCHAR','14':'CHAR','261':'BLOB','35':'TIMESTAMP'}[n]
def single(r):return r['KEY_KIND']+' '+r['KEY_NAME']
buf=['# Справочник структуры ТОПАЗ-АЗС','',
'Firebird '+rows[0]['ENGINE_VERSION']+' · 115 таблиц · 1 245 полей · 205 внешних ключей · 23 процедуры · 398 триггеров','',
'Источник — topaz-schema.txt. Имена сохраняют регистр. В SQL заключайте их в двойные кавычки. Типы показаны по системным кодам. Для NUMERIC известен масштаб, точность не выгружена. Длина в байтах не равна количеству символов. «Да» в столбце обязательности соответствует флагу поля. Знак «—» означает отсутствие этого флага. У составных ключей порядок столбцов в исходном отчёте не указан. Перечень ограничений не включает отдельные индексы.', '',
'## Таблицы','', ' · '.join(f'[{t}](#{t.lower()})' for t in tabs),'','[Процедуры](#procedures)','']
for t in tabs:
 buf+=['## '+t,'','| Поле | Тип | Байт | Обязательное | Ограничения и ссылки |','|---|---|---:|:---:|---|']
 for r in tabs[t]:
  refs=[('→ '+x['REF_TABLE']+'.'+x['REF_COLUMN'] if x['REF_TABLE']!='<null>' else single(x)) for x in keys[t] if x['KEY_COLUMN']==r['COLUMN_NAME']]
  buf.append('| '+' | '.join([r['COLUMN_NAME'],typ(r),r['BYTE_LENGTH'],'Да' if r['REQUIRED_FLAG']=='1' else '—',', '.join(refs)])+' |')
 if trigs[t]:
  buf+=['','Триггеры и их коды RDB$TRIGGER_TYPE','']+['- '+x['TRIG_NAME']+' ('+x['TRIG_KIND']+')'+(' · отключён' if x['DISABLED_FLAG']=='1' else '') for x in trigs[t]]
 buf+=['']
buf+=['<a id="procedures"></a>','## Процедуры','','Указаны имена и параметры. Выгрузка не содержит исходного кода или правил вызова.','','| Имя | Вход | Выход |','|---|---|---|']
for p,args in procs.items():
 buf+=['| '+p+' | '+' | '.join(', '.join(r['ARG_NAME']+' '+typ(r) for r in args if r['ARG_DIRECTION']==d) or '—' for d in ['0','1'])+' |']
(root/'schema.md').write_text('\n'.join(buf)+'\n')
start='''SET BAIL ON;
SET LIST ON;
SET COUNT OFF;
SET TRANSACTION READ ONLY NO WAIT ISOLATION LEVEL SNAPSHOT;
'''
scope='''WITH picked AS (
  SELECT FIRST 1 s."SessionID", s."SessionNum", s."StartDateTime", s."EndDateTime", s."Deleted", s."RegFault"
  FROM "sysSessions" s
  WHERE s."EndDateTime" > s."StartDateTime"
    AND s."EndDateTime" <= CURRENT_TIMESTAMP AND s."Deleted" = 0
  ORDER BY s."EndDateTime" DESC, s."SessionID" DESC
)
'''
queries=[]
def add(q):queries.append(scope+q.strip()+';\n')
add('''
SELECT p."SessionID" AS PICKED_SESSION_ID, p."SessionNum" AS SHIFT_NUMBER,
       p."StartDateTime" AS SHIFT_START, p."EndDateTime" AS SHIFT_END,
       p."RegFault" AS FAULT_FLAG
FROM picked p''')
add('''
SELECT o."StatusOrder" AS FUEL_STATUS, o."PaymentModeID" AS PAY_MODE,
       o."FuelID" AS FUEL_ID, o."TankID" AS TANK_ID, COUNT(*) AS ORDER_COUNT,
       SUM(o."VolumeOrdered") AS VOL_ORDERED, SUM(o."Volume") AS VOL_RECORDED,
       SUM(o."Amount") AS FUEL_AMOUNT, SUM(o."AmountCash") AS CASH_AMOUNT,
       SUM(o."AmountCashless") AS NONCASH_AMOUNT, SUM(o."AmountDiscount") AS DISCOUNT_AMOUNT,
       SUM(o."AmountBonuses") AS BONUS_AMOUNT
FROM picked p JOIN "flOrders" o ON o."SessionID" = p."SessionID"
GROUP BY o."StatusOrder", o."PaymentModeID", o."FuelID", o."TankID"''')
add('''
SELECT t."TankID" AS SHIFT_TANK_ID, t."TankNum" AS TANK_NUM, t."FuelName" AS FUEL_NAME,
       t."StartFuelVolume" AS START_VOLUME, t."ReceptVolume" AS RECEIPT_VOLUME,
       t."PumpVolume" AS PUMP_VOLUME, t."FactFuelVolume" AS FACT_VOLUME,
       t."InDuctVolume" AS IN_DUCT, t."OutDuctVolume" AS OUT_DUCT,
       t."LossVolume" AS LOSS_VOLUME, t."SurplusVolume" AS SURPLUS_VOLUME
FROM picked p JOIN "flSesTanks" t ON t."SessionID" = p."SessionID"
ORDER BY t."TankNum"''')
add('''
SELECT r."TankID" AS RECEIPT_TANK, r."FuelID" AS FUEL_ID, COUNT(*) AS RECEIPT_COUNT,
       SUM(r."DocVolume") AS DOC_VOLUME, SUM(r."Discrepancy") AS RECEIPT_DIFF
FROM picked p JOIN "flRecepts" r ON r."SessionID" = p."SessionID"
GROUP BY r."TankID", r."FuelID"''')
add('''
SELECT a."TankID" AS TECH_TANK, a."FuelID" AS FUEL_ID, COUNT(*) AS TECH_COUNT,
       SUM(a."Volume") AS TECH_RETURN_VOLUME
FROM picked p JOIN "flTechReturns" a ON a."SessionID" = p."SessionID"
GROUP BY a."TankID", a."FuelID"''')
add('''
SELECT f."TankID" AS REGISTER_TANK, f."FuelID" AS FUEL_ID, f."DocTypeID" AS DOC_TYPE,
       y."Name" AS DOC_KIND, COUNT(*) AS MOVEMENT_COUNT, SUM(f."Volume") AS REGISTER_VOLUME
FROM picked p JOIN "rgFuels" f ON f."SessionID" = p."SessionID"
LEFT JOIN "sysDocTypes" y ON y."DocTypeID" = f."DocTypeID"
GROUP BY f."TankID", f."FuelID", f."DocTypeID", y."Name"''')
for lines in [False,True]:
 head=('''COUNT(*) AS LINE_COUNT, COUNT(DISTINCT h."FastTradeHID") AS CHECKS_WITH_LINES,
       SUM(d."Amount") AS LINE_AMOUNT, SUM(d."Total") AS LINE_TOTAL,
       SUM(d."NdsAmount") AS LINE_TAX''' if lines else '''COUNT(*) AS HEADER_COUNT, SUM(h."AmountCash") AS HEADER_CASH,
       SUM(h."AmountCashless") AS HEADER_NONCASH, SUM(h."AmountDiscount") AS HEADER_DISCOUNT,
       SUM(h."AmountBonuses") AS HEADER_BONUSES''')
 link='JOIN "trFastTradeD" d ON d."FastTradeHID" = h."FastTradeHID"' if lines else ''
 add(f'''
SELECT h."Status" AS SHOP_{'LINE' if lines else 'HEAD'}_STATUS, h."IsReturn" AS RETURN_FLAG,
       b."Name" AS FLAG_NAME, h."StorageID" AS STORAGE_ID, h."PaymentModeID" AS PAY_MODE,
       {head}
FROM picked p JOIN "trFastTradeH" h ON h."SessionID" = p."SessionID"
{link}
LEFT JOIN "dcBooleans" b ON b."BooleanID" = h."IsReturn"
GROUP BY h."Status", h."IsReturn", b."Name", h."StorageID", h."PaymentModeID"''')
end="""SELECT 'SHIFT_CHECK_COMPLETE' AS EXPORT_STATUS FROM RDB$DATABASE;
ROLLBACK;
QUIT;
"""
sql=start+'\n'+'\n'.join(queries)+'\n'+end
(root/'Shift.sql').write_bytes(sql.replace('\n','\r\n').encode('ascii'))
print('Checked', len(tabs), 'tables and',len(groups['REL_NAME']),'key components.',len(queries),'queries.')
launch=(root/'launch.template').read_text().replace('SQLHASH',hashlib.sha256((root/'Shift.sql').read_bytes()).hexdigest().upper())
(root/'Запуск.txt').write_bytes(launch.replace('\n','\r\n').encode('utf-8-sig'))
with zipfile.ZipFile(root/'Topaz-Shift.zip','w',zipfile.ZIP_DEFLATED) as z:
 for name in ['Shift.sql','Запуск.txt']:z.write(root/name,name)
with zipfile.ZipFile(root/'Topaz-Shift.zip') as z:
 assert not z.testzip() and hashlib.sha256(z.read('Shift.sql')).hexdigest().upper() in z.read('Запуск.txt').decode('utf-8-sig')
