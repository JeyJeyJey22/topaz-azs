"""Read the aggregate isql output of Shift.sql. No direct database access."""
from pathlib import Path
from decimal import Decimal as D
import re,sys
def reconcile(path):
 rows=[dict(line.strip().split(None,1) for line in block.splitlines()) for block in re.split(r'\n\s*\n',path.read_text('utf-8-sig').strip())]
 if rows[-1].get('EXPORT_STATUS')!='SHIFT_CHECK_COMPLETE' or 'PICKED_SESSION_ID' not in rows[0]:
  raise ValueError('Ожидался полный отчёт Shift.sql с выбранной сменой')
 s=rows[0]
 def group(field):return [r for r in rows if field in r]
 orders=group('ORDER_COUNT')
 tanks=group('SHIFT_TANK_ID')
 movements=[r for r in group('REGISTER_TANK') if r['DOC_TYPE']=='6' and r['DOC_KIND']=='Отпуск топлива']
 def total(records,key):return sum((D(x[key]) for x in records),D(0))
 def fmt(n):return f'{n:,.2f}'.replace(',',' ').replace('.',',')
 amount=total(orders,'FUEL_AMOUNT')
 cash=total(orders,'CASH_AMOUNT')
 noncash=total(orders,'NONCASH_AMOUNT')
 out=[f"# Сверка смены № {s['SHIFT_NUMBER']}",'',f"ТОПАЗ-АЗС · {s['SHIFT_START'][:19]} — {s['SHIFT_END'][:19]} · SessionID {s['PICKED_SESSION_ID']} · RegFault {s['FAULT_FLAG']}",'',
 f"По отчёту {path.name} зарегистрировано {total(orders,'ORDER_COUNT')} заказов на {fmt(total(orders,'VOL_RECORDED'))} л. Сумма заказов {fmt(amount)} ₽. Поля наличных и безналичных оплат содержат {fmt(cash)} и {fmt(noncash)} ₽ соответственно.",'',
 '## Резервуары','',
 '| № | ID | Марка | Заказы | Начало, л | Заказы, л | По смене, л | Регистр, л | Сверка |','|---:|---:|---|---:|---:|---:|---:|---:|---|']
 ids={r['SHIFT_TANK_ID'] for r in tanks}|{r['TANK_ID'] for r in orders}|{r['REGISTER_TANK'] for r in movements}
 for i in sorted(ids,key=lambda i:next((int(t['TANK_NUM']) for t in tanks if t['SHIFT_TANK_ID']==i),99999)):
  t=next((x for x in tanks if x['SHIFT_TANK_ID']==i),None)
  if t is None:
   out.append(f'| — | {i} | — | — | — | — | — | — | Нет данных резервуара |')
   continue
  oo=[x for x in orders if x['TANK_ID']==i]
  mm=[x for x in movements if x['REGISTER_TANK']==i]
  v=total(oo,'VOL_RECORDED')
  r=total(mm,'REGISTER_VOLUME')
  a=total(oo,'ORDER_COUNT')
  ok=v==D(t['PUMP_VOLUME'])==-r and a==total(mm,'MOVEMENT_COUNT')
  out.append(f"| {t['TANK_NUM']} | {i} | {t['FUEL_NAME']} | {a} | {fmt(D(t['START_VOLUME']))} | {fmt(v)} | {fmt(D(t['PUMP_VOLUME']))} | {fmt(r)} | {'Сходится' if ok else 'Проверить'} |")
 out+=['',f"Сравниваем суммы и количество по резервуарам. В регистре отпуск отражён со знаком минус. Строк без фактического замера FactFuelVolume — {sum(t['FACT_VOLUME']=='<null>' for t in tanks)} из {len(tanks)}. Сводка не подтверждает поштучное соответствие заказов движениям или физические остатки.",'','## Оплаты','',
 '| Код | Заказы | Заказано, л | Отпуск, л | Сумма, ₽ | Наличные, ₽ | Безналичные, ₽ | Разница, ₽ |','|---|---:|---:|---:|---:|---:|---:|---:|']
 for m in sorted(set(x['PAY_MODE'] for x in orders))+['Итого']:
  oo=[x for x in orders if m=='Итого' or x['PAY_MODE']==m]
  vv=[total(oo,k) for k in ('VOL_ORDERED','VOL_RECORDED','FUEL_AMOUNT','CASH_AMOUNT','NONCASH_AMOUNT')]
  out.append(f"| {m} | {total(oo,'ORDER_COUNT')} | "+' | '.join(fmt(v) for v in vv+[vv[2]-vv[3]-vv[4]])+' |')
 out+=['','Разница равна сумме заказов за вычетом двух полей оплаты. Она не устанавливает недостачу. До выгрузки в 1С нужны названия способов оплаты и сверка с отчётом кассы. Объём заказа не заменяет фактический отпуск.','','## Магазин','',f"Документов по заголовкам — {total(group('HEADER_COUNT'),'HEADER_COUNT')}. Строк — {total(group('LINE_COUNT'),'LINE_COUNT')}. Для проверки сопоставления нужна смена с документами магазина."]
 return '\n'.join(out)+'\n'
if __name__=='__main__':print(reconcile(Path(sys.argv[1])))
