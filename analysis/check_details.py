"""Cross-check the exported groups. Does not connect to Firebird."""
from pathlib import Path
from decimal import Decimal as D
from collections import Counter
import re
def load(name,mark):
    raw=(Path.home()/'Downloads'/name).read_text('utf-8-sig')
    rows=[dict(line.strip().split(None,1) for line in block.splitlines()) for block in re.split(r'\n\s*\n',raw.strip())]
    assert rows[-1].get('EXPORT_STATUS')==mark
    return rows
a=load('shift-check.txt','SHIFT_CHECK_COMPLETE')
b=load('detail289.txt','DETAIL_COMPLETE')
assert a[0]['PICKED_SESSION_ID']==b[0]['CHECK_SESSION_ID']=='289'
for k in ['SHIFT_NUMBER','SHIFT_START','SHIFT_END']:assert a[0][k]==b[0][k]
def sums(records,keys):
    c=Counter()
    for r in records:
        if 'ORDER_COUNT' not in r:continue
        for field in keys.split():
            c[r.get('PAY_CODE',r.get('PAY_MODE')),r['TANK_ID'],r['FUEL_STATUS'],keys.split().index(field)]+=D(r[field])
    return c
assert sums(a,'ORDER_COUNT VOL_ORDERED VOL_RECORDED FUEL_AMOUNT CASH_AMOUNT NONCASH_AMOUNT')==sums(b,'ORDER_COUNT REQUESTED RECORDED ORDER_AMOUNT CASH_AMOUNT NONCASH_AMOUNT')
def total(rs,k):return sum((D(x[k]) for x in rs if k in x),D(0))
for m in ['101','103','104','105',None]:
    rr=[r for r in b if 'PAY_CODE' in r and (not m or r['PAY_CODE']==m)]
    print(m or 'ALL',*[total(rr,k) for k in 'ORDER_COUNT RECORDED ORDER_AMOUNT CASH_AMOUNT NONCASH_AMOUNT PAY_DIFF_COUNT'.split()],total(rr,'ORDER_AMOUNT')-total(rr,'CASH_AMOUNT')-total(rr,'NONCASH_AMOUNT'))
for code,cash in [('101','2'),('104','3')]:
    assert total([r for r in b if r.get('PAY_CODE')==code],'ORDER_AMOUNT')==total([r for r in b if r.get('CASH_ID')==cash],'REGISTER_AMOUNT')
assert total(b,'ORDER_AMOUNT')-total(b,'CASH_AMOUNT')-total(b,'NONCASH_AMOUNT')==D('1942.37')
assert total(b,'REGISTER_AMOUNT')==D('10256.79')
assert total(b,'REGISTER_AMOUNT')+sum(D(r['ORDER_AMOUNT']) for r in b if r.get('PAY_CODE') in ('103','105'))==total(b,'ORDER_AMOUNT')
assert total(b,'SHOP_HEADERS_289')==0 and total(b,'SHOP_SESSION_ID')==250 and total(b,'LINE_TOTAL')==275
print('Cash register:',total(b,'REGISTER_AMOUNT'),'Rows:',total(b,'ENTRY_COUNT'))
